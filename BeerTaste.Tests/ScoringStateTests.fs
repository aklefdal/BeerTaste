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

    let rejected: obj array seq = [
        [| Setup; Finish |]
        [| Setup; Reopen |]
        [| Scoring; Open |]
        [| Scoring; Reopen |]
        [| Closed; Open |]
        [| Closed; Finish |]
    ]

    [<Theory>]
    [<MemberData(nameof rejected)>]
    let ``Other transitions are rejected`` (state: ScoringState) (command: StateCommand) =
        Assert.Equal(Error(InvalidTransition(state, command)), ScoringState.transition state command)

    [<Fact>]
    let ``No command leads back to Setup`` () =
        for state in [ Setup; Scoring; Closed ] do
            for command in [ Open; Finish; Reopen ] do
                Assert.NotEqual(Ok Setup, ScoringState.transition state command)

module ParseTests =
    [<Fact>]
    let ``toString and tryParse round-trip every state`` () =
        for state in [ Setup; Scoring; Closed ] do
            Assert.Equal(
                Some state,
                state
                |> ScoringState.toString
                |> ScoringState.tryParse
            )

    [<Fact>]
    let ``tryParse returns None for unknown value`` () =
        Assert.Equal(None, ScoringState.tryParse "Presented")

module EntityTests =
    let makeBeerTaste state = {
        BeerTasteGuid = Guid.NewGuid().ToString()
        ShortName = "test2026"
        Description = "Test tasting"
        Date = DateOnly(2026, 11, 4)
        ScoringState = state
    }

    [<Fact>]
    let ``BeerTaste round-trips through entity in every state`` () =
        for state in [ Setup; Scoring; Closed ] do
            let beerTaste = makeBeerTaste state

            let roundTripped =
                beerTaste
                |> BeerTasteStorage.beertasteToEntity
                |> BeerTasteStorage.entityToBeerTaste

            Assert.Equal(beerTaste, roundTripped)

    [<Fact>]
    let ``Legacy entity without ScoringState is Closed`` () =
        let entity = TableEntity(Guid.NewGuid().ToString(), "legacy")
        entity.Add("Description", "Old tasting")
        entity.Add("Date", "2024-03-01")

        let beerTaste = BeerTasteStorage.entityToBeerTaste entity

        Assert.Equal(Closed, beerTaste.ScoringState)
        Assert.Equal("Old tasting", beerTaste.Description)

    [<Fact>]
    let ``Entity with unknown ScoringState is Closed`` () =
        let entity = TableEntity(Guid.NewGuid().ToString(), "odd")
        entity.Add("Date", "2024-03-01")
        entity.Add("ScoringState", "Bogus")

        Assert.Equal(Closed, (BeerTasteStorage.entityToBeerTaste entity).ScoringState)

module CanWriteTests =
    let cases: obj array seq = [
        [| Actor.Taster; Setup; false |]
        [| Actor.Taster; Scoring; true |]
        [| Actor.Taster; Closed; false |]
        [| Actor.Admin; Setup; false |]
        [| Actor.Admin; Scoring; true |]
        [| Actor.Admin; Closed; true |]
    ]

    [<Theory>]
    [<MemberData(nameof cases)>]
    let ``canWrite follows actor and state`` (actor: Actor) (state: ScoringState) (expected: bool) =
        Assert.Equal(expected, ScoreWrites.canWrite actor state)
