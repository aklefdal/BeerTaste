module BeerTaste.Tests.ScoringStateTests

open System
open Azure.Data.Tables
open Xunit
open BeerTaste.Common

module TransitionTests =
    [<Fact>]
    let ``Open moves Setup to Scoring`` () =
        Assert.Equal(Ok Scoring, ScoringState.transition Setup Open)

    [<Fact>]
    let ``Finish moves Scoring to Closed`` () =
        Assert.Equal(Ok Closed, ScoringState.transition Scoring Finish)

    [<Fact>]
    let ``Reopen moves Closed to Scoring`` () =
        Assert.Equal(Ok Scoring, ScoringState.transition Closed Reopen)

    [<Fact>]
    let ``Present moves Closed to Presented`` () =
        Assert.Equal(Ok Presented, ScoringState.transition Closed Present)

    [<Fact>]
    let ``Unpresent moves Presented to Closed`` () =
        Assert.Equal(Ok Closed, ScoringState.transition Presented Unpresent)

    let rejected: obj array seq = [
        [| Setup; Finish |]
        [| Setup; Reopen |]
        [| Scoring; Open |]
        [| Scoring; Reopen |]
        [| Closed; Open |]
        [| Closed; Finish |]
        [| Closed; Unpresent |]
        [| Setup; Present |]
        [| Setup; Unpresent |]
        [| Scoring; Present |]
        [| Scoring; Unpresent |]
        [| Presented; Open |]
        [| Presented; Finish |]
        [| Presented; Reopen |]
        [| Presented; Present |]
    ]

    [<Theory>]
    [<MemberData(nameof rejected)>]
    let ``Other transitions are rejected`` (state: ScoringState) (command: StateCommand) =
        Assert.Equal(Error(InvalidTransition(state, command)), ScoringState.transition state command)

    [<Fact>]
    let ``No command leads back to Setup`` () =
        for state in [ Setup; Scoring; Closed; Presented ] do
            for command in
                [
                    Open
                    Finish
                    Reopen
                    Present
                    Unpresent
                ] do
                Assert.NotEqual(Ok Setup, ScoringState.transition state command)

module ParseTests =
    [<Fact>]
    let ``toString and tryParse round-trip every state`` () =
        for state in [ Setup; Scoring; Closed; Presented ] do
            Assert.Equal(
                Some state,
                state
                |> ScoringState.toString
                |> ScoringState.tryParse
            )

    [<Fact>]
    let ``tryParse returns None for unknown value`` () =
        Assert.Equal(None, ScoringState.tryParse "Bogus")

module EntityTests =
    let makeBeerTaste state = {
        BeerTasteGuid = Guid.NewGuid().ToString()
        ShortName = "test2026"
        Description = "Test tasting"
        Date = DateOnly(2026, 11, 4)
        ScoringState = state
        ResultsSent = None
        AdminEmail = None
    }

    [<Fact>]
    let ``BeerTaste round-trips through entity in every state`` () =
        for state in [ Setup; Scoring; Closed; Presented ] do
            let beerTaste = makeBeerTaste state

            let roundTripped =
                beerTaste
                |> BeerTasteStorage.beertasteToEntity
                |> BeerTasteStorage.entityToBeerTaste

            Assert.Equal(beerTaste, roundTripped)

    [<Fact>]
    let ``Legacy entity without ScoringState is Presented`` () =
        let entity = TableEntity(Guid.NewGuid().ToString(), "legacy")
        entity.Add("Description", "Old tasting")
        entity.Add("Date", "2024-03-01")

        let beerTaste = BeerTasteStorage.entityToBeerTaste entity

        Assert.Equal(Presented, beerTaste.ScoringState)
        Assert.Equal("Old tasting", beerTaste.Description)
        Assert.Equal(None, beerTaste.ResultsSent)

    [<Fact>]
    let ``ResultsSent round-trips through entity`` () =
        let sentAt = DateTimeOffset(2026, 12, 1, 22, 15, 30, TimeSpan.Zero)

        let beerTaste = {
            makeBeerTaste Presented with
                ResultsSent = Some(sentAt, 4)
        }

        let roundTripped =
            beerTaste
            |> BeerTasteStorage.beertasteToEntity
            |> BeerTasteStorage.entityToBeerTaste

        Assert.Equal(beerTaste, roundTripped)

    [<Fact>]
    let ``ResultsSent is None when only one of the properties is present`` () =
        let entity = TableEntity(Guid.NewGuid().ToString(), "half")
        entity.Add("Date", "2024-03-01")
        entity.Add("ScoringState", "Presented")
        entity.Add("ResultsSentCount", 3)

        Assert.Equal(None, (BeerTasteStorage.entityToBeerTaste entity).ResultsSent)

    [<Fact>]
    let ``Entity with unknown ScoringState is Closed`` () =
        let entity = TableEntity(Guid.NewGuid().ToString(), "odd")
        entity.Add("Date", "2024-03-01")
        entity.Add("ScoringState", "Bogus")

        Assert.Equal(Closed, (BeerTasteStorage.entityToBeerTaste entity).ScoringState)

module ResultsVisibilityTests =
    let cases: obj array seq = [
        [| true; Setup; true |]
        [| true; Scoring; true |]
        [| true; Closed; true |]
        [| true; Presented; true |]
        [| false; Setup; false |]
        [| false; Scoring; false |]
        [| false; Closed; false |]
        [| false; Presented; true |]
    ]

    [<Theory>]
    [<MemberData(nameof cases)>]
    let ``canSee follows admin and state`` (isAdmin: bool) (state: ScoringState) (expected: bool) =
        Assert.Equal(expected, ResultsVisibility.canSee isAdmin state)

module CanWriteTests =
    let cases: obj array seq = [
        [| Actor.Taster; Setup; false |]
        [| Actor.Taster; Scoring; true |]
        [| Actor.Taster; Closed; false |]
        [| Actor.Admin; Setup; false |]
        [| Actor.Admin; Scoring; true |]
        [| Actor.Admin; Closed; true |]
        [| Actor.Taster; Presented; false |]
        [| Actor.Admin; Presented; false |]
    ]

    [<Theory>]
    [<MemberData(nameof cases)>]
    let ``canWrite follows actor and state`` (actor: Actor) (state: ScoringState) (expected: bool) =
        Assert.Equal(expected, ScoreWrites.canWrite actor state)

module TasterEditsTests =
    let cases: obj array seq = [
        [| Setup; true; true |]
        [| Scoring; true; false |]
        [| Closed; true; false |]
        [| Presented; false; false |]
    ]

    [<Theory>]
    [<MemberData(nameof cases)>]
    let ``canEdit and canAddOrRemove follow state`` (state: ScoringState) (canEdit: bool) (canAddOrRemove: bool) =
        Assert.Equal(canEdit, TasterEdits.canEdit state)
        Assert.Equal(canAddOrRemove, TasterEdits.canAddOrRemove state)

module BeerEditsTests =
    let cases: obj array seq = [
        [| Setup; true; true |]
        [| Scoring; true; false |]
        [| Closed; true; false |]
        [| Presented; false; false |]
    ]

    [<Theory>]
    [<MemberData(nameof cases)>]
    let ``canEdit and canAddOrRemove follow state`` (state: ScoringState) (canEdit: bool) (canAddOrRemove: bool) =
        Assert.Equal(canEdit, BeerEdits.canEdit state)
        Assert.Equal(canAddOrRemove, BeerEdits.canAddOrRemove state)

module OpenScoringTests =
    let cases: obj array seq = [
        [| 2; 2; ([]: OpenRequirement list) |]
        [| 1; 5; [ NeedsTwoBeers ] |]
        [| 5; 1; [ NeedsTwoTasters ] |]
        [|
            0
            0
            [ NeedsTwoBeers; NeedsTwoTasters ]
        |]
        [|
            1
            1
            [ NeedsTwoBeers; NeedsTwoTasters ]
        |]
    ]

    [<Theory>]
    [<MemberData(nameof cases)>]
    let ``missingRequirements needs two beers and two tasters``
        (beerCount: int)
        (tasterCount: int)
        (expected: OpenRequirement list)
        =
        Assert.Equal<OpenRequirement list>(expected, OpenScoring.missingRequirements beerCount tasterCount)
