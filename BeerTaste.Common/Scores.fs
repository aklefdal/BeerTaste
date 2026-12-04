namespace BeerTaste.Common

open System
open System.Threading.Tasks
open Azure
open Azure.Data.Tables

/// <summary>
/// Represents a taster's score for a specific beer.
/// ScoreValue is optional to handle missing or incomplete ratings.
/// </summary>
type Score = {
    /// The ID of the beer being rated
    BeerId: int
    /// Name of the taster providing the score
    TasterName: string
    /// Optional integer score (typically 1-10). None indicates missing/incomplete data.
    ScoreValue: int option
} with
    /// Composite row key for Azure Table Storage: "BeerId|TasterName"
    member this.RowKey = $"{this.BeerId}|{this.TasterName}"

/// Score rows to write (under the new name) and delete (under the old name) when a taster is renamed.
type RenamePlan = {
    Write: Score list
    Delete: Score list
}

/// <summary>
/// Azure Table Storage operations for score data.
/// Handles conversion between Score domain type and TableEntity, CRUD operations,
/// and validation functions (hasScores, isComplete).
/// </summary>
module Scores =
    /// <summary>Converts an Azure TableEntity to a Score domain object.</summary>
    let entityToScore (entity: TableEntity) : Score = {
        BeerId =
            entity.GetInt32("BeerId")
            |> Option.ofNullable
            |> Option.get
        TasterName = entity.GetString("TasterName")
        ScoreValue = entity.GetInt32("ScoreValue") |> Option.ofNullable
    }

    let scoreToEntity (beerTasteGuid: string) (score: Score) : TableEntity =
        let entity = TableEntity(beerTasteGuid, score.RowKey)
        entity.Add("BeerId", score.BeerId)
        entity.Add("TasterName", score.TasterName)
        entity.Add("ScoreValue", score.ScoreValue |> Option.toNullable)
        entity

    let fetchScores (storage: BeerTasteTableStorage) (beerTasteGuid: string) : Score list =
        storage.ScoresTableClient.Query<TableEntity>(filter = $"PartitionKey eq '{beerTasteGuid}'")
        |> Seq.map entityToScore
        |> Seq.toList

    [<Literal>]
    let MinScore = 1

    [<Literal>]
    let MaxScore = 10

    /// A stored score value is valid when it is missing (None) or between 1 and 10.
    let isValidValue (value: int option) : bool =
        match value with
        | None -> true
        | Some v -> v >= MinScore && v <= MaxScore

    /// Parses a submitted form value: "" (or whitespace) means clear (None), "1".."10" a score.
    let parseValue (input: string) : Result<int option, string> =
        match Option.ofObj input |> Option.map _.Trim() with
        | None
        | Some "" -> Ok None
        | Some text ->
            match Int32.TryParse(text) with
            | true, v when isValidValue (Some v) -> Ok(Some v)
            | _ -> Error $"Score must be between {MinScore} and {MaxScore}"

    /// Every (beerId, tasterName) pair that has no score row yet.
    let missingPairs (beers: Beer list) (tasters: Taster list) (scores: Score list) : (int * string) list =
        let existing =
            scores
            |> List.map (fun s -> s.BeerId, s.TasterName)
            |> Set.ofList

        [
            for beer in beers do
                for taster in tasters do
                    if not (existing.Contains(beer.Id, taster.Name)) then
                        yield beer.Id, taster.Name
        ]

    /// Inserts an empty score row for every missing (beer, taster) pair. Existing rows are never touched.
    let ensureMatrix
        (storage: BeerTasteTableStorage)
        (beerTasteGuid: string)
        (beers: Beer list)
        (tasters: Taster list)
        : Task =
        let existing = fetchScores storage beerTasteGuid

        missingPairs beers tasters existing
        |> List.map (fun (beerId, tasterName) ->
            scoreToEntity beerTasteGuid {
                BeerId = beerId
                TasterName = tasterName
                ScoreValue = None
            })
        |> Storage.addEntitiesBatch storage.ScoresTableClient

    /// Writes a single score (insert or replace). ScoreValue = None clears the score but keeps the row.
    /// Values outside 1-10 are rejected and nothing is written.
    let upsertScore
        (storage: BeerTasteTableStorage)
        (beerTasteGuid: string)
        (score: Score)
        : Task<Result<unit, string>> =
        task {
            if not (isValidValue score.ScoreValue) then
                return Error $"Score must be between {MinScore} and {MaxScore}"
            else
                let! _ =
                    storage.ScoresTableClient.UpsertEntityAsync(
                        scoreToEntity beerTasteGuid score,
                        TableUpdateMode.Replace
                    )

                return Ok()
        }

    /// Which score rows to write and delete when a taster is renamed from oldName to newName.
    /// Every row under oldName (empty ones included) moves to newName. If a row under newName already exists
    /// for the beer (a retry, or a score posted during the rename), an empty old row does not overwrite it.
    /// Other tasters' rows are never part of the plan.
    let renamePlan (oldName: string) (newName: string) (scores: Score list) : RenamePlan =
        let oldScores =
            scores
            |> List.filter (fun s -> s.TasterName = oldName)

        let newValues =
            scores
            |> List.filter (fun s -> s.TasterName = newName)
            |> List.map (fun s -> s.BeerId, s.ScoreValue)
            |> Map.ofList

        let keepsExisting (old: Score) =
            old.ScoreValue.IsNone
            && newValues
               |> Map.tryFind old.BeerId
               |> Option.exists Option.isSome

        {
            Write =
                oldScores
                |> List.filter (keepsExisting >> not)
                |> List.map (fun s -> { s with TasterName = newName })
            Delete = oldScores
        }

    /// Moves a taster's score rows to a new name in table transactions of at most 100 actions
    /// (each upsert of the new row comes before the delete of the old one).
    let moveScores (storage: BeerTasteTableStorage) (beerTasteGuid: string) (oldName: string) (newName: string) : Task =
        task {
            let plan = renamePlan oldName newName (fetchScores storage beerTasteGuid)

            let written =
                plan.Write
                |> List.map (fun s -> s.BeerId, s)
                |> Map.ofList

            let actions =
                plan.Delete
                |> List.collect (fun old -> [
                    match written |> Map.tryFind old.BeerId with
                    | Some score ->
                        TableTransactionAction(
                            TableTransactionActionType.UpsertReplace,
                            scoreToEntity beerTasteGuid score
                        )
                    | None -> ()
                    TableTransactionAction(
                        TableTransactionActionType.Delete,
                        scoreToEntity beerTasteGuid old,
                        ETag.All
                    )
                ])

            for chunk in actions |> List.chunkBySize 100 do
                let! _ = storage.ScoresTableClient.SubmitTransactionAsync(chunk)
                ()
        }

    let hasScores (scores: Score list) : bool =
        scores
        |> List.exists (fun s -> s.ScoreValue |> Option.isSome)

    let isComplete (scores: Score list) : bool =
        scores
        |> List.forall (fun s -> s.ScoreValue |> Option.isSome)
