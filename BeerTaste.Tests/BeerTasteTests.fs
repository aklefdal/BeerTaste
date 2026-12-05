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

module ValidateNewEventTests =
    let existing = [ "Jul2026"; "paske2027" ]

    let validate shortName =
        BeerTasteStorage.validateNewEvent existing shortName "Christmas" "2026-12-18"

    [<Fact>]
    let ``Valid input is accepted`` () =
        Assert.Equal(
            Ok("jul-2026_b", "Christmas tasting", DateOnly(2026, 12, 18)),
            BeerTasteStorage.validateNewEvent existing "jul-2026_b" "Christmas tasting" "2026-12-18"
        )

    [<Fact>]
    let ``Values are trimmed`` () =
        Assert.Equal(
            Ok("jul2025", "Christmas", DateOnly(2025, 12, 18)),
            BeerTasteStorage.validateNewEvent existing "  jul2025 " " Christmas  " " 2025-12-18 "
        )

    [<Theory>]
    [<InlineData("")>]
    [<InlineData("   ")>]
    let ``Missing short name`` (shortName: string) =
        Assert.Equal(Error [ NewEventError.ShortNameMissing ], validate shortName)

    [<Fact>]
    let ``Short name of one character is too short`` () =
        Assert.Equal(Error [ NewEventError.ShortNameInvalid ], validate "j")

    [<Fact>]
    let ``Short name of two and forty characters is allowed`` () =
        Assert.True((validate "jx").IsOk)
        Assert.True((validate (String('a', 40))).IsOk)

    [<Fact>]
    let ``Short name of 41 characters is too long`` () =
        Assert.Equal(Error [ NewEventError.ShortNameInvalid ], validate (String('a', 41)))

    [<Theory>]
    [<InlineData("jul 2026")>]
    [<InlineData("jul/2026")>]
    [<InlineData("jul'2026")>]
    [<InlineData("ølsmaking")>]
    let ``Short name with invalid characters`` (shortName: string) =
        Assert.Equal(Error [ NewEventError.ShortNameInvalid ], validate shortName)

    [<Fact>]
    let ``Short name taken with other casing`` () =
        Assert.Equal(Error [ NewEventError.ShortNameTaken ], validate "JUL2026")

    [<Fact>]
    let ``Every error is collected`` () =
        Assert.Equal(
            Error [
                NewEventError.ShortNameMissing
                NewEventError.DateInvalid
            ],
            BeerTasteStorage.validateNewEvent existing "" "Christmas" "2026-13-40"
        )

    [<Fact>]
    let ``All three kinds of error at once`` () =
        Assert.Equal(
            Error [
                NewEventError.ShortNameInvalid
                NewEventError.DescriptionTooLong
                NewEventError.DateInvalid
            ],
            BeerTasteStorage.validateNewEvent existing "jul 2026" (String('a', 201)) ""
        )
