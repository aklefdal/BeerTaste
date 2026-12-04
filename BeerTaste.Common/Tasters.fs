namespace BeerTaste.Common

open System
open System.Text.RegularExpressions
open System.Threading.Tasks
open Azure
open Azure.Data.Tables

type Taster = {
    Name: string
    Email: string option
    BirthYear: int option
    /// Secret scoring token for the personal link /score/{token}. None for events created before tokens existed.
    Token: string option
}

/// <summary>
/// Lookup table from a taster's secret scoring token to the event and taster it belongs to.
/// PartitionKey = token, RowKey = "", properties BeerTasteGuid and TasterName.
/// </summary>
module TasterTokens =
    /// Creates a new random token: 122 random bits as 32 lowercase hex characters (URL-safe).
    let newToken () : string = Guid.NewGuid().ToString("N")

    let private tokenFormat = Regex("^[0-9a-f]{32}$", RegexOptions.Compiled)

    /// True if the value has the shape of a token created by newToken.
    let isWellFormed (token: string) : bool =
        not (isNull token) && tokenFormat.IsMatch(token)

    let tokenToEntity (token: string) (beerTasteGuid: string) (tasterName: string) : TableEntity =
        let entity = TableEntity(token, "")
        entity.Add("BeerTasteGuid", beerTasteGuid)
        entity.Add("TasterName", tasterName)
        entity

    /// Resolves a token to (beerTasteGuid, tasterName). Malformed or unknown tokens give None.
    let resolve (storage: BeerTasteTableStorage) (token: string) : (string * string) option =
        if not (isWellFormed token) then
            None
        else
            let response = storage.TasterTokensTableClient.GetEntityIfExists<TableEntity>(token, "")

            if response.HasValue then
                let entity = response.Value

                match
                    entity.GetString("BeerTasteGuid") |> Option.ofObj, entity.GetString("TasterName") |> Option.ofObj
                with
                | Some beerTasteGuid, Some tasterName -> Some(beerTasteGuid, tasterName)
                | _ -> None
            else
                None

/// Why a submitted taster field (signup form or admin edit) was rejected.
type TasterFieldError =
    | NameMissing
    | NameTooLong
    | NameInvalidCharacters
    | EmailMissing
    | EmailInvalid
    | BirthYearMissing
    | BirthYearInvalid

/// Why a single-taster write was refused.
type TasterWriteError =
    /// Another taster in the event already has the name
    | NameTaken
    /// The taster to change does not exist (any more)
    | TasterNotFound

/// Why an admin's taster edit or add (Tasters page) was rejected.
type TasterAdminError =
    /// A field is missing or invalid
    | Field of TasterFieldError
    /// Another taster in the event already has the name (case-insensitive, trimmed)
    | NameAlreadyTaken
    /// Another taster in the event already has the email address (only checked when adding)
    | EmailAlreadyUsed

module Tasters =
    [<Literal>]
    let MaxNameLength = 40

    [<Literal>]
    let MinBirthYear = 1900

    /// `|` separates beer id and taster name in score RowKeys; `/ \ # ?` are not allowed in Table Storage keys.
    let private forbiddenNameChars = set [ '|'; '/'; '\\'; '#'; '?' ]

    let private emailFormat =
        Regex(
            @"^[^@\s]+@[^@\s]+\.[^@\s.]+$",
            RegexOptions.Compiled
            ||| RegexOptions.CultureInvariant
        )

    let private trimmed (input: string) : string =
        input
        |> Option.ofObj
        |> Option.map _.Trim()
        |> Option.defaultValue ""

    /// Required, trimmed, at most 40 characters, no `| / \ # ?` and no control characters.
    let validateName (input: string) : Result<string, TasterFieldError> =
        let name = trimmed input

        if name = "" then
            Error NameMissing
        elif name.Length > MaxNameLength then
            Error NameTooLong
        elif
            name
            |> Seq.exists (fun c -> Char.IsControl c || forbiddenNameChars.Contains c)
        then
            Error NameInvalidCharacters
        else
            Ok name

    /// Required, trimmed, of the shape local@domain.tld.
    let validateEmail (input: string) : Result<string, TasterFieldError> =
        let email = trimmed input

        if email = "" then
            Error EmailMissing
        elif
            email.Length > 254
            || not (emailFormat.IsMatch email)
        then
            Error EmailInvalid
        else
            Ok email

    /// Required, a whole year from 1900 to the current year.
    let validateBirthYear (currentYear: int) (input: string) : Result<int, TasterFieldError> =
        match trimmed input with
        | "" -> Error BirthYearMissing
        | text ->
            match Int32.TryParse(text, Globalization.NumberStyles.None, Globalization.CultureInfo.InvariantCulture) with
            | true, year when year >= MinBirthYear && year <= currentYear -> Ok year
            | _ -> Error BirthYearInvalid

    /// An empty value is allowed (None); a given value must pass the validator.
    let private optional (validate: string -> Result<'T, TasterFieldError>) (input: string) =
        match trimmed input with
        | "" -> Ok None
        | _ -> validate input |> Result.map Some

    let private collect name email birthYear : Result<Taster, TasterFieldError list> =
        let errorOf =
            function
            | Error e -> [ e ]
            | Ok _ -> []

        match name, email, birthYear with
        | Ok name, Ok email, Ok birthYear ->
            Ok {
                Name = name
                Email = email
                BirthYear = birthYear
                Token = None
            }
        | _ -> Error(errorOf name @ errorOf email @ errorOf birthYear)

    /// Signup: name, email and birth year are all required. The result has no token yet.
    let validateSignup
        (currentYear: int)
        (name: string)
        (email: string)
        (birthYear: string)
        : Result<Taster, TasterFieldError list> =
        collect
            (validateName name)
            (validateEmail email |> Result.map Some)
            (validateBirthYear currentYear birthYear
             |> Result.map Some)

    /// Admin edit: the name is required, email and birth year may be empty but must be valid when given.
    let validateDetails
        (currentYear: int)
        (name: string)
        (email: string)
        (birthYear: string)
        : Result<Taster, TasterFieldError list> =
        collect (validateName name) (optional validateEmail email) (optional (validateBirthYear currentYear) birthYear)

    let private sameText (a: string) (b: string) =
        String.Equals(trimmed a, trimmed b, StringComparison.OrdinalIgnoreCase)

    /// True if a taster in the list has the name, compared case-insensitively after trimming.
    let nameTaken (tasters: Taster list) (name: string) : bool =
        tasters
        |> List.exists (fun t -> sameText t.Name name)

    /// The taster with the email address, compared case-insensitively after trimming.
    let findByEmail (tasters: Taster list) (email: string) : Taster option =
        if trimmed email = "" then
            None
        else
            tasters
            |> List.tryFind (fun t -> t.Email |> Option.exists (sameText email))

    /// validateDetails rules plus uniqueness against `others`: the name always, the email only if `checkEmail`.
    /// Every error is collected, in field order (name, email, birth year).
    let private validateAdmin
        (currentYear: int)
        (others: Taster list)
        (checkEmail: bool)
        (name: string)
        (email: string)
        (birthYear: string)
        : Result<Taster, TasterAdminError list> =
        let name =
            validateName name
            |> Result.mapError Field
            |> Result.bind (fun name ->
                if nameTaken others name then
                    Error NameAlreadyTaken
                else
                    Ok name)

        let email =
            optional validateEmail email
            |> Result.mapError Field
            |> Result.bind (fun email ->
                match email with
                | Some address when checkEmail && (findByEmail others address).IsSome -> Error EmailAlreadyUsed
                | _ -> Ok email)

        let birthYear =
            optional (validateBirthYear currentYear) birthYear
            |> Result.mapError Field

        let errorOf =
            function
            | Error e -> [ e ]
            | Ok _ -> []

        match name, email, birthYear with
        | Ok name, Ok email, Ok birthYear ->
            Ok {
                Name = name
                Email = email
                BirthYear = birthYear
                Token = None
            }
        | _ -> Error(errorOf name @ errorOf email @ errorOf birthYear)

    /// Admin edit of the taster `originalName`: validateDetails rules, and the name must not belong to another
    /// taster (renaming to one's own name in another case is allowed). The email is not checked for uniqueness.
    let validateAdminEdit
        (currentYear: int)
        (tasters: Taster list)
        (originalName: string)
        (name: string)
        (email: string)
        (birthYear: string)
        : Result<Taster, TasterAdminError list> =
        let others =
            tasters
            |> List.filter (fun t -> t.Name <> originalName)

        validateAdmin currentYear others false name email birthYear

    /// Admin add: validateDetails rules (email and birth year optional), and neither the name nor the email may
    /// belong to a taster in the event. The result has no token yet.
    let validateAdminAdd
        (currentYear: int)
        (tasters: Taster list)
        (name: string)
        (email: string)
        (birthYear: string)
        : Result<Taster, TasterAdminError list> =
        validateAdmin currentYear tasters true name email birthYear

    /// The taster as a new signup: same details with a fresh token.
    let withNewToken (newToken: unit -> string) (taster: Taster) : Taster = {
        taster with
            Token = Some(newToken ())
    }

    /// The edited details, keeping the stored taster's token (tokens never change on an admin edit).
    let withDetails (existing: Taster) (updated: Taster) : Taster = { updated with Token = existing.Token }

    let tasterToEntity (beerTasteGuid: string) (taster: Taster) : TableEntity =
        let entity = TableEntity(beerTasteGuid, taster.Name)
        entity.Add("Email", taster.Email |> Option.toObj)
        entity.Add("BirthYear", taster.BirthYear |> Option.toNullable)
        entity.Add("Token", taster.Token |> Option.toObj)
        entity

    let entityToTaster (entity: TableEntity) : Taster = {
        Name = entity.RowKey
        Email = entity.GetString("Email") |> Option.ofObj
        BirthYear = entity.GetInt32("BirthYear") |> Option.ofNullable
        Token = entity.GetString("Token") |> Option.ofObj
    }

    let fetchTasters (storage: BeerTasteTableStorage) (beerTasteGuid: string) : Taster list =
        storage.TastersTableClient.Query<TableEntity>(filter = $"PartitionKey eq '{beerTasteGuid}'")
        |> Seq.map entityToTaster
        |> Seq.toList
        |> List.sortBy _.Name

    let tryFetchTaster (storage: BeerTasteTableStorage) (beerTasteGuid: string) (name: string) : Taster option =
        let response = storage.TastersTableClient.GetEntityIfExists<TableEntity>(beerTasteGuid, name)

        if response.HasValue then
            Some(entityToTaster response.Value)
        else
            None

    /// Upserts the token row of a taster, pointing the token at the taster's current name.
    let writeTokenRow (storage: BeerTasteTableStorage) (beerTasteGuid: string) (taster: Taster) : Task =
        task {
            match taster.Token with
            | Some token ->
                let! _ =
                    storage.TasterTokensTableClient.UpsertEntityAsync(
                        TasterTokens.tokenToEntity token beerTasteGuid taster.Name,
                        TableUpdateMode.Replace
                    )

                ()
            | None -> ()
        }

    /// Adds one taster (a signup) with a new token. The insert fails with NameTaken if the exact name already
    /// exists, also when it was taken concurrently. The caller checks case-insensitive uniqueness first.
    let addTaster
        (storage: BeerTasteTableStorage)
        (beerTasteGuid: string)
        (taster: Taster)
        : Task<Result<Taster, TasterWriteError>> =
        task {
            let added = withNewToken TasterTokens.newToken taster

            let! inserted =
                task {
                    try
                        let! _ = storage.TastersTableClient.AddEntityAsync(tasterToEntity beerTasteGuid added)
                        return true
                    with :? RequestFailedException as ex when ex.Status = 409 ->
                        return false
                }

            if not inserted then
                return Error NameTaken
            else
                do! writeTokenRow storage beerTasteGuid added
                return Ok added
        }

    /// Removes one taster and their token row, so their scoring link stops working. Only used in Setup,
    /// when the taster has no score rows yet.
    let removeTaster (storage: BeerTasteTableStorage) (beerTasteGuid: string) (taster: Taster) : Task =
        task {
            let! _ = storage.TastersTableClient.DeleteEntityAsync(beerTasteGuid, taster.Name, ETag.All)

            match taster.Token with
            | Some token ->
                let! _ = storage.TasterTokensTableClient.DeleteEntityAsync(token, "", ETag.All)
                ()
            | None -> ()
        }

    /// Replaces the details of a taster whose name is unchanged, keeping the stored token.
    let updateDetails
        (storage: BeerTasteTableStorage)
        (beerTasteGuid: string)
        (updated: Taster)
        : Task<Result<Taster, TasterWriteError>> =
        task {
            match tryFetchTaster storage beerTasteGuid updated.Name with
            | None -> return Error TasterNotFound
            | Some existing ->
                let taster = withDetails existing updated

                let! _ =
                    storage.TastersTableClient.UpsertEntityAsync(
                        tasterToEntity beerTasteGuid taster,
                        TableUpdateMode.Replace
                    )

                return Ok taster
        }

    /// Gives every incoming taster a token: an existing taster with the same name keeps their token,
    /// anyone else (new name, or existing taster without a token) gets a new one from newToken.
    /// Tasters that are not in the incoming list are dropped.
    let assignTokens (existing: Taster list) (incoming: Taster list) (newToken: unit -> string) : Taster list =
        let existingTokens =
            existing
            |> List.choose (fun t -> t.Token |> Option.map (fun token -> t.Name, token))
            |> Map.ofList

        incoming
        |> List.map (fun taster ->
            let token =
                existingTokens
                |> Map.tryFind taster.Name
                |> Option.defaultWith newToken

            { taster with Token = Some token })

    /// Replaces the tasters of an event while keeping the tokens of tasters whose name is unchanged.
    /// Removed tasters and their token rows are deleted, the rest are upserted with their token rows.
    let replaceTasters
        (storage: BeerTasteTableStorage)
        (beerTasteGuid: string)
        (incoming: Taster list)
        : Task<Taster list> =
        task {
            let existing = fetchTasters storage beerTasteGuid
            let merged = assignTokens existing incoming TasterTokens.newToken
            let incomingNames = incoming |> List.map _.Name |> Set.ofList

            let removed =
                existing
                |> List.filter (fun t -> not (incomingNames.Contains t.Name))

            for taster in removed do
                let! _ = storage.TastersTableClient.DeleteEntityAsync(beerTasteGuid, taster.Name, ETag.All)

                match taster.Token with
                | Some token ->
                    let! _ = storage.TasterTokensTableClient.DeleteEntityAsync(token, "", ETag.All)
                    ()
                | None -> ()

            for taster in merged do
                let! _ =
                    storage.TastersTableClient.UpsertEntityAsync(
                        tasterToEntity beerTasteGuid taster,
                        TableUpdateMode.Replace
                    )

                match taster.Token with
                | Some token ->
                    let! _ =
                        storage.TasterTokensTableClient.UpsertEntityAsync(
                            TasterTokens.tokenToEntity token beerTasteGuid taster.Name,
                            TableUpdateMode.Replace
                        )

                    ()
                | None -> ()

            return merged |> List.sortBy _.Name
        }
