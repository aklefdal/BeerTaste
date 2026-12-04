namespace BeerTaste.Common

open System.Threading.Tasks
open Azure
open Azure.Data.Tables

/// <summary>
/// Admin edits of a single taster. Tasters are keyed by name, so a rename rewrites the score rows, the taster
/// row and the token row. Lives after Scores.fs because a rename moves score rows.
/// </summary>
module TasterUpdates =
    let private hasScoresUnder (storage: BeerTasteTableStorage) (beerTasteGuid: string) (name: string) =
        Scores.fetchScores storage beerTasteGuid
        |> List.exists (fun s -> s.TasterName = name)

    let private tokenPointsTo (storage: BeerTasteTableStorage) (taster: Taster) (name: string) =
        taster.Token
        |> Option.bind (TasterTokens.resolve storage)
        |> Option.exists (fun (_, tasterName) -> tasterName = name)

    /// Renames a taster, keeping their token and every score row. Steps, each atomic on its own:
    /// 1. score rows move to the new name (transactions of at most 100 actions),
    /// 2. the taster row is re-added under the new name and the old one deleted (one transaction),
    /// 3. the token row is pointed at the new name.
    /// If an earlier rename stopped after step 2, running it again finishes steps 1 and 3.
    let renameTaster
        (storage: BeerTasteTableStorage)
        (beerTasteGuid: string)
        (oldName: string)
        (updated: Taster)
        : Task<Result<Taster, TasterWriteError>> =
        task {
            let newName = updated.Name

            match
                Tasters.tryFetchTaster storage beerTasteGuid oldName,
                Tasters.tryFetchTaster storage beerTasteGuid newName
            with
            | Some old, None ->
                let renamed = Tasters.withDetails old updated
                do! Scores.moveScores storage beerTasteGuid oldName newName

                let actions = [
                    TableTransactionAction(TableTransactionActionType.Add, Tasters.tasterToEntity beerTasteGuid renamed)
                    TableTransactionAction(
                        TableTransactionActionType.Delete,
                        Tasters.tasterToEntity beerTasteGuid old,
                        ETag.All
                    )
                ]

                let! moved =
                    task {
                        try
                            let! _ = storage.TastersTableClient.SubmitTransactionAsync(actions)
                            return true
                        with :? TableTransactionFailedException as ex when ex.Status = 409 ->
                            return false
                    }

                if not moved then
                    return Error NameTaken
                else
                    do! Tasters.writeTokenRow storage beerTasteGuid renamed
                    return Ok renamed
            | None, Some current when
                hasScoresUnder storage beerTasteGuid oldName
                || tokenPointsTo storage current oldName
                ->
                // Retry of a rename that stopped after the taster row was moved
                let renamed = Tasters.withDetails current updated
                do! Scores.moveScores storage beerTasteGuid oldName newName

                let! _ =
                    storage.TastersTableClient.UpsertEntityAsync(
                        Tasters.tasterToEntity beerTasteGuid renamed,
                        TableUpdateMode.Replace
                    )

                do! Tasters.writeTokenRow storage beerTasteGuid renamed
                return Ok renamed
            | _, Some _ -> return Error NameTaken
            | None, None -> return Error TasterNotFound
        }

    /// Applies an admin edit of the taster stored as originalName: a detail-only edit replaces the row and
    /// keeps the token, a changed name is a rename (see renameTaster).
    let updateTaster
        (storage: BeerTasteTableStorage)
        (beerTasteGuid: string)
        (originalName: string)
        (updated: Taster)
        : Task<Result<Taster, TasterWriteError>> =
        if originalName = updated.Name then
            Tasters.updateDetails storage beerTasteGuid updated
        else
            renameTaster storage beerTasteGuid originalName updated
