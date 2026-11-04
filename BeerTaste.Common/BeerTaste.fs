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
}

module BeerTasteStorage =
    let beertasteToEntity (beerTaste: BeerTaste) : TableEntity =
        let entity = TableEntity(beerTaste.BeerTasteGuid, beerTaste.ShortName)
        entity.Add("Description", beerTaste.Description)
        entity.Add("Date", beerTaste.Date.ToString("yyyy-MM-dd"))
        entity.Add("ScoringState", ScoringState.toString beerTaste.ScoringState)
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
        }

        let entity = beertasteToEntity beerTaste
        table.AddEntity(entity) |> ignore
        beerTasteGuid

    /// Events created before scoring states existed have no ScoringState property and are treated as Closed.
    let entityToBeerTaste (entity: TableEntity) : BeerTaste = {
        BeerTasteGuid = entity.PartitionKey
        ShortName = entity.RowKey
        Description =
            entity.GetString("Description")
            |> Option.ofObj
            |> Option.defaultValue ""
        Date = entity.GetString("Date") |> DateOnly.Parse
        ScoringState =
            entity.GetString("ScoringState")
            |> Option.ofObj
            |> Option.bind ScoringState.tryParse
            |> Option.defaultValue Closed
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
