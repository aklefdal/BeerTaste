namespace BeerTaste.Common

open System
open System.Threading.Tasks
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

    let hasScores (scores: Score list) : bool =
        scores
        |> List.exists (fun s -> s.ScoreValue |> Option.isSome)

    let isComplete (scores: Score list) : bool =
        scores
        |> List.forall (fun s -> s.ScoreValue |> Option.isSome)
