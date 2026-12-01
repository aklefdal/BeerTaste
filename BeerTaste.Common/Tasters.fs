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

module Tasters =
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
