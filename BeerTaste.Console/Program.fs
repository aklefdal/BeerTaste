module BeerTaste.Console.Program

open Spectre.Console
open OfficeOpenXml
open BeerTaste.Console.Configuration
open BeerTaste.Console.Workflow
open FsToolkit.ErrorHandling

// Set EPPlus license for non-commercial use (EPPlus 8.x API)
do ExcelPackage.License.SetNonCommercialPersonal("Alf Kåre Lefdal")

let workflow (args: string[]) =
    option {
        let! setup = args |> getConsoleSetup
        let beerTasteGuid = setupBeerTaste setup
        let! _beers = verifyBeers setup beerTasteGuid
        let! _tasters = verifyTasters setup beerTasteGuid
        // Scoring, presenting and the results email are done on the web
        AnsiConsole.MarkupLine($"[cyan]Run the tasting from the admin dashboard: {adminUrl setup beerTasteGuid}[/]")
    }

[<EntryPoint>]
let main args =
    try
        match args |> workflow with
        | Some() -> 0
        | None -> 1

    with ex ->
        AnsiConsole.MarkupLineInterpolated($"[red]Error: {ex.Message}[/]")
        1
