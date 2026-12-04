namespace BeerTaste.Common

open System
open Azure
open Azure.Data.Tables

type BeerTaste = {
    BeerTasteGuid: string
    ShortName: string
    Description: string
    Date: DateOnly
    ScoringState: ScoringState
    /// When the results email was last sent and how many emails were sent. None if never sent.
    ResultsSent: (DateTimeOffset * int) option
    /// The assigned event admin's email address (trimmed, as entered). None if no event admin is assigned.
    AdminEmail: string option
}

/// Why submitted event details were rejected.
type EventDetailsError =
    | DescriptionTooLong
    | DateInvalid

module BeerTasteStorage =
    let private resultsSentAtProperty = "ResultsSentAt"
    let private resultsSentCountProperty = "ResultsSentCount"
    let private adminEmailProperty = "AdminEmail"

    [<Literal>]
    let MaxDescriptionLength = 200

    let beertasteToEntity (beerTaste: BeerTaste) : TableEntity =
        let entity = TableEntity(beerTaste.BeerTasteGuid, beerTaste.ShortName)
        entity.Add("Description", beerTaste.Description)
        entity.Add("Date", beerTaste.Date.ToString("yyyy-MM-dd"))
        entity.Add("ScoringState", ScoringState.toString beerTaste.ScoringState)

        match beerTaste.ResultsSent with
        | Some(sentAt, count) ->
            entity.Add(resultsSentAtProperty, sentAt.ToString("o"))
            entity.Add(resultsSentCountProperty, count)
        | None -> ()

        match beerTaste.AdminEmail with
        | Some email -> entity.Add(adminEmailProperty, email)
        | None -> ()

        entity

    let getBeerTasteGuid (table: TableClient) (shortName: string) : string option =
        table.Query<TableEntity>(filter = $"RowKey eq '{shortName}'")
        |> Seq.map _.PartitionKey
        |> Seq.tryHead

    let addBeerTaste (table: TableClient) (shortName: string) (description: string) (date: DateOnly) =
        let beerTasteGuid = Guid.NewGuid().ToString()

        let beerTaste = {
            BeerTasteGuid = beerTasteGuid
            ShortName = shortName
            Description = description
            Date = date
            ScoringState = Setup
            ResultsSent = None
            AdminEmail = None
        }

        let entity = beertasteToEntity beerTaste
        table.AddEntity(entity) |> ignore
        beerTasteGuid

    /// Events created before scoring states existed have no ScoringState property and are treated as Presented,
    /// so their results stay public. An unreadable value is treated as Closed, which keeps results hidden.
    let entityToBeerTaste (entity: TableEntity) : BeerTaste = {
        BeerTasteGuid = entity.PartitionKey
        ShortName = entity.RowKey
        Description =
            entity.GetString("Description")
            |> Option.ofObj
            |> Option.defaultValue ""
        Date = entity.GetString("Date") |> DateOnly.Parse
        ScoringState =
            match entity.GetString("ScoringState") |> Option.ofObj with
            | None -> Presented
            | Some value ->
                ScoringState.tryParse value
                |> Option.defaultValue Closed
        ResultsSent =
            match
                entity.GetString(resultsSentAtProperty)
                |> Option.ofObj,
                entity.GetInt32(resultsSentCountProperty)
                |> Option.ofNullable
            with
            | Some sentAt, Some count ->
                match
                    DateTimeOffset.TryParse(
                        sentAt,
                        Globalization.CultureInfo.InvariantCulture,
                        Globalization.DateTimeStyles.RoundtripKind
                    )
                with
                | true, parsed -> Some(parsed, count)
                | false, _ -> None
            | _ -> None
        AdminEmail =
            entity.GetString(adminEmailProperty)
            |> Option.ofObj
            |> Option.map _.Trim()
            |> Option.filter (fun email -> email <> "")
    }

    let fetchBeerTaste (storage: BeerTasteTableStorage) (beerTasteGuid: string) : BeerTaste option =
        storage.BeerTasteTableClient.Query<TableEntity>(filter = $"PartitionKey eq '{beerTasteGuid}'")
        |> Seq.tryHead
        |> Option.map entityToBeerTaste

    /// Changes only the ScoringState property of the event (merge update).
    let setScoringState (storage: BeerTasteTableStorage) (beerTaste: BeerTaste) (state: ScoringState) : unit =
        let entity = TableEntity(beerTaste.BeerTasteGuid, beerTaste.ShortName)
        entity.Add("ScoringState", ScoringState.toString state)

        storage.BeerTasteTableClient.UpdateEntity(entity, ETag.All, TableUpdateMode.Merge)
        |> ignore

    /// Records when the results email was sent and how many emails were sent (merge update).
    let recordResultsSent
        (storage: BeerTasteTableStorage)
        (beerTaste: BeerTaste)
        (sentAt: DateTimeOffset)
        (count: int)
        : unit =
        let entity = TableEntity(beerTaste.BeerTasteGuid, beerTaste.ShortName)
        entity.Add(resultsSentAtProperty, sentAt.ToString("o"))
        entity.Add(resultsSentCountProperty, count)

        storage.BeerTasteTableClient.UpdateEntity(entity, ETag.All, TableUpdateMode.Merge)
        |> ignore

    /// Sets or clears the assigned event admin (merge update). A merge cannot remove a property,
    /// so None is written as "", which entityToBeerTaste reads as None.
    let setAdminEmail (storage: BeerTasteTableStorage) (beerTaste: BeerTaste) (email: string option) : unit =
        let entity = TableEntity(beerTaste.BeerTasteGuid, beerTaste.ShortName)

        entity.Add(
            adminEmailProperty,
            email
            |> Option.map _.Trim()
            |> Option.defaultValue ""
        )

        storage.BeerTasteTableClient.UpdateEntity(entity, ETag.All, TableUpdateMode.Merge)
        |> ignore

    /// Changes only the Description and Date properties of the event (merge update).
    let updateDetails
        (storage: BeerTasteTableStorage)
        (beerTaste: BeerTaste)
        (description: string)
        (date: DateOnly)
        : unit =
        let entity = TableEntity(beerTaste.BeerTasteGuid, beerTaste.ShortName)
        entity.Add("Description", description)
        entity.Add("Date", date.ToString("yyyy-MM-dd"))

        storage.BeerTasteTableClient.UpdateEntity(entity, ETag.All, TableUpdateMode.Merge)
        |> ignore

    /// Validates the event details from the Home page form. The description (trimmed) may be empty and has at
    /// most 200 characters; the date must be a valid calendar date written yyyy-MM-dd. Every error is collected.
    let validateDetails (description: string) (dateText: string) : Result<string * DateOnly, EventDetailsError list> =
        let trimmed (input: string) =
            input
            |> Option.ofObj
            |> Option.map _.Trim()
            |> Option.defaultValue ""

        let description = trimmed description

        let date =
            match
                DateOnly.TryParseExact(
                    trimmed dateText,
                    "yyyy-MM-dd",
                    Globalization.CultureInfo.InvariantCulture,
                    Globalization.DateTimeStyles.None
                )
            with
            | true, date -> Some date
            | false, _ -> None

        match description.Length <= MaxDescriptionLength, date with
        | true, Some date -> Ok(description, date)
        | descriptionOk, date ->
            Error [
                if not descriptionOk then
                    DescriptionTooLong
                if date.IsNone then
                    DateInvalid
            ]
