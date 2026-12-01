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
}

module BeerTasteStorage =
    let private resultsSentAtProperty = "ResultsSentAt"
    let private resultsSentCountProperty = "ResultsSentCount"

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
