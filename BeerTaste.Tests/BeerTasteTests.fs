module BeerTaste.Tests.BeerTasteTests

open System
open Azure.Data.Tables
open Xunit
open BeerTaste.Common

let makeBeerTaste adminEmail = {
    BeerTasteGuid = Guid.NewGuid().ToString()
    ShortName = "jul2026"
    Description = "Christmas tasting"
    Date = DateOnly(2026, 12, 18)
    ScoringState = Setup
    ResultsSent = None
    AdminEmail = adminEmail
}

module AdminEmailEntityTests =
    [<Fact>]
    let ``BeerTaste with admin email round-trips through entity`` () =
        let beerTaste = makeBeerTaste (Some "Kari@Example.com")

        let roundTripped =
            beerTaste
            |> BeerTasteStorage.beertasteToEntity
            |> BeerTasteStorage.entityToBeerTaste

        Assert.Equal(beerTaste, roundTripped)

    [<Fact>]
    let ``BeerTaste without admin email round-trips through entity`` () =
        let beerTaste = makeBeerTaste None
        let entity = BeerTasteStorage.beertasteToEntity beerTaste

        Assert.False(entity.ContainsKey "AdminEmail")
        Assert.Equal(beerTaste, BeerTasteStorage.entityToBeerTaste entity)

    [<Fact>]
    let ``Empty admin email (a cleared assignment) is read as None`` () =
        let entity = TableEntity(Guid.NewGuid().ToString(), "cleared")
        entity.Add("Date", "2026-12-18")
        entity.Add("ScoringState", "Setup")
        entity.Add("AdminEmail", "")

        Assert.Equal(None, (BeerTasteStorage.entityToBeerTaste entity).AdminEmail)

module ValidateDetailsTests =
    [<Fact>]
    let ``Empty description is allowed`` () =
        Assert.Equal(Ok("", DateOnly(2026, 12, 18)), BeerTasteStorage.validateDetails "" "2026-12-18")

    [<Fact>]
    let ``Description is trimmed`` () =
        Assert.Equal(Ok("Jul", DateOnly(2026, 12, 18)), BeerTasteStorage.validateDetails "  Jul " "2026-12-18")

    [<Fact>]
    let ``Description of 200 characters is allowed`` () =
        let description = String('a', 200)
        Assert.Equal(Ok(description, DateOnly(2026, 12, 18)), BeerTasteStorage.validateDetails description "2026-12-18")

    [<Fact>]
    let ``Description of 201 characters is too long`` () =
        Assert.Equal(Error [ DescriptionTooLong ], BeerTasteStorage.validateDetails (String('a', 201)) "2026-12-18")

    [<Fact>]
    let ``Impossible date is invalid`` () =
        Assert.Equal(Error [ DateInvalid ], BeerTasteStorage.validateDetails "Jul" "2026-13-40")

    [<Fact>]
    let ``Empty date is invalid`` () =
        Assert.Equal(Error [ DateInvalid ], BeerTasteStorage.validateDetails "Jul" "")

    [<Fact>]
    let ``Every error is collected`` () =
        Assert.Equal(
            Error [ DescriptionTooLong; DateInvalid ],
            BeerTasteStorage.validateDetails (String('a', 201)) "18.12.2026"
        )
