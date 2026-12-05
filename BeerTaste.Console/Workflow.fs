module BeerTaste.Console.Workflow

open System
open Spectre.Console
open BeerTaste.Common
open BeerTaste.Common.Beers
open BeerTaste.Common.BeerTasteStorage
open BeerTaste.Console.Beers
open BeerTaste.Console.Tasters
open BeerTaste.Console.Configuration

/// The event's scoring state. A missing event is treated as locked (Closed) to be safe.
let getScoringState (setup: ConsoleSetup) (beerTasteGuid: string) : ScoringState =
    fetchBeerTaste setup.TableStorage beerTasteGuid
    |> Option.map _.ScoringState
    |> Option.defaultValue Closed

/// Beers and tasters may only be pushed while the event is in Setup.
let isLocked (setup: ConsoleSetup) (beerTasteGuid: string) : bool =
    getScoringState setup beerTasteGuid <> Setup

let printLocked (what: string) (setup: ConsoleSetup) (beerTasteGuid: string) =
    let state =
        getScoringState setup beerTasteGuid
        |> ScoringState.toString

    AnsiConsole.MarkupLine(
        $"[yellow]{what} are locked because scoring has opened (state: {state}). Nothing was written to Azure Table Storage.[/]"
    )

// Prompt user if they are done editing beers
let promptDoneEditingBeers () : bool =
    AnsiConsole.Confirm("[yellow]Are you done editing the beers?[/]", false)

let verifyBeers (setup: ConsoleSetup) (beerTasteGuid: string) : Beer list option =
    try
        let beers = readBeers setup.ExcelFilePath
        AnsiConsole.MarkupLine($"[green]Found {beers.Length} beer(s) in the Excel file.[/]")

        if isLocked setup beerTasteGuid then
            printLocked "Beers" setup beerTasteGuid
            Some beers
        // Only ask if the user is done editing when there are 2 or more beers
        elif beers.Length <= 1 then
            AnsiConsole.MarkupLine("[yellow]Please continue editing the beers in the Excel file.[/]")
            None
        elif promptDoneEditingBeers () then
            AnsiConsole.MarkupLine("[cyan]Creating TastersSchema worksheet...[/]")
            createTastersSchema setup.ExcelFilePath beers
            AnsiConsole.MarkupLine("[green]TastersSchema worksheet created successfully![/]")

            try
                AnsiConsole.MarkupLine("[cyan]Saving beers to Azure Table Storage...[/]")
                (deleteBeersForBeerTaste setup.TableStorage.BeersTableClient beerTasteGuid).GetAwaiter().GetResult()
                (addBeers setup.TableStorage.BeersTableClient beerTasteGuid beers).GetAwaiter().GetResult()
                AnsiConsole.MarkupLine($"[green]Successfully saved {beers.Length} beer(s) to Azure Table Storage.[/]")
                Some beers
            with ex ->
                AnsiConsole.MarkupLine($"[red]Warning: Could not save beers to Azure Table Storage: {ex.Message}[/]")
                None
        else
            AnsiConsole.MarkupLine("[yellow]Please continue editing the beers in the Excel file.[/]")
            None
    with ex ->
        AnsiConsole.MarkupLine($"[red]Warning: Could not read beers from Excel file: {ex.Message}[/]")
        None

// Prompt user for description
let promptForDescription () : string =
    AnsiConsole.Prompt(
        TextPrompt<string>("Enter [green]description[/]:")
            .PromptStyle("yellow")
            .ValidationErrorMessage("[red]Description cannot be empty[/]")
            .Validate(fun input ->
                if String.IsNullOrWhiteSpace(input) then
                    ValidationResult.Error("[red]Description cannot be empty[/]")
                else
                    ValidationResult.Success())
    )

// Prompt user for date
let promptForDate () : DateOnly =
    AnsiConsole.Prompt(
        TextPrompt<string>("Enter [green]date[/] (yyyy-MM-dd):")
            .PromptStyle("yellow")
            .ValidationErrorMessage("[red]Invalid date format. Use yyyy-MM-dd[/]")
            .Validate(fun input ->
                match DateOnly.TryParse(input) with
                | true, _ -> ValidationResult.Success()
                | false, _ -> ValidationResult.Error("[red]Invalid date format. Use yyyy-MM-dd[/]"))
    )
    |> DateOnly.Parse

let setupBeerTaste (setup: ConsoleSetup) : string =
    match getBeerTasteGuid setup.TableStorage.BeerTasteTableClient setup.ShortName with
    | None ->
        AnsiConsole.MarkupLine($"[cyan]BeerTaste '{setup.ShortName}' not found. Creating new entry...[/]")

        let description = promptForDescription ()
        let date = promptForDate ()

        let beerTasteGuid =
            addBeerTaste setup.TableStorage.BeerTasteTableClient setup.ShortName description date None

        let dateStr = date.ToString("yyyy-MM-dd")
        AnsiConsole.MarkupLine($"[green]Successfully added BeerTaste '{setup.ShortName}'![/]")
        AnsiConsole.MarkupLine($"  Description: [yellow]{description}[/]")
        AnsiConsole.MarkupLine($"  Date: [yellow]{dateStr}[/]")
        beerTasteGuid
    | Some beerTasteGuid ->
        AnsiConsole.MarkupLine($"[green]BeerTaste with short name '{setup.ShortName}' found.[/]")
        beerTasteGuid

let promptDoneEditingTasters () : bool =
    AnsiConsole.Confirm("[yellow]Are you done editing the tasters?[/]", false)

let adminUrl (setup: ConsoleSetup) (beerTasteGuid: string) =
    $"{setup.ResultsBaseUrl}/{beerTasteGuid}/admin"

let verifyTasters (setup: ConsoleSetup) (beerTasteGuid: string) : Taster list option =
    try
        let tasters = readTasters setup.ExcelFilePath
        AnsiConsole.MarkupLine($"[green]Found {tasters.Length} taster(s) in the Excel file.[/]")

        if isLocked setup beerTasteGuid then
            printLocked "Tasters" setup beerTasteGuid
            Some tasters
        // Only ask if the user is done editing when there are 2 or more tasters
        elif tasters.Length <= 1 then
            AnsiConsole.MarkupLine("[yellow]Please continue editing the tasters in the Excel file.[/]")
            None
        elif promptDoneEditingTasters () then
            try
                AnsiConsole.MarkupLine("[cyan]Saving tasters to Azure Table Storage...[/]")

                // Keeps the scoring tokens (personal links) of tasters whose name is unchanged
                let saved =
                    (BeerTaste.Common.Tasters.replaceTasters setup.TableStorage beerTasteGuid tasters)
                        .GetAwaiter()
                        .GetResult()

                AnsiConsole.MarkupLine($"[green]Successfully saved {saved.Length} taster(s) to Azure Table Storage.[/]")
                Some saved
            with ex ->
                AnsiConsole.MarkupLine($"[red]Warning: Could not save tasters to Azure Table Storage: {ex.Message}[/]")
                None
        else
            Some tasters
    with ex ->
        AnsiConsole.MarkupLine($"[red]Warning: Could not read tasters from Excel file: {ex.Message}[/]")
        None
