module BeerTaste.Tests.ScoresTests

open Xunit
open BeerTaste.Common
open BeerTaste.Tests.TestHelpers

module HasScoresTests =
    [<Fact>]
    let ``hasScores returns false for empty list`` () =
        let scores = []
        Assert.False(Scores.hasScores scores)

    [<Fact>]
    let ``hasScores returns false when all scores are None`` () =
        let scores = [
            makeScore 1 "Alice" None
            makeScore 2 "Alice" None
        ]

        Assert.False(Scores.hasScores scores)

    [<Fact>]
    let ``hasScores returns true when at least one score has a value`` () =
        let scores = [
            makeScore 1 "Alice" (Some 7)
            makeScore 2 "Alice" None
        ]

        Assert.True(Scores.hasScores scores)

    [<Fact>]
    let ``hasScores returns true when all scores have values`` () =
        let scores = [
            makeScore 1 "Alice" (Some 7)
            makeScore 2 "Alice" (Some 8)
        ]

        Assert.True(Scores.hasScores scores)

module IsCompleteTests =
    [<Fact>]
    let ``isComplete returns true for empty list`` () =
        let scores = []
        Assert.True(Scores.isComplete scores)

    [<Fact>]
    let ``isComplete returns false when any score is None`` () =
        let scores = [
            makeScore 1 "Alice" (Some 7)
            makeScore 2 "Alice" None
        ]

        Assert.False(Scores.isComplete scores)

    [<Fact>]
    let ``isComplete returns true when all scores have values`` () =
        let scores = [
            makeScore 1 "Alice" (Some 7)
            makeScore 2 "Alice" (Some 8)
        ]

        Assert.True(Scores.isComplete scores)

    [<Fact>]
    let ``isComplete returns false when all scores are None`` () =
        let scores = [
            makeScore 1 "Alice" None
            makeScore 2 "Alice" None
        ]

        Assert.False(Scores.isComplete scores)

module MissingPairsTests =
    let beers = [
        makeBeer 1 "A" "P" 5.0 30.0
        makeBeer 2 "B" "P" 6.0 40.0
        makeBeer 3 "C" "P" 7.0 50.0
    ]

    let tasters = [
        makeTaster "Alice" None
        makeTaster "Bob" None
        makeTaster "Carol" None
        makeTaster "Dave" None
    ]

    [<Fact>]
    let ``all pairs are missing when there are no scores`` () =
        let missing = Scores.missingPairs beers tasters []

        Assert.Equal(12, missing.Length)
        Assert.Equal(12, missing |> List.distinct |> List.length)
        Assert.Contains((3, "Dave"), missing)

    [<Fact>]
    let ``only pairs without a row are missing in a partial matrix`` () =
        let scores = [
            makeScore 1 "Alice" (Some 7)
            makeScore 1 "Bob" None
            makeScore 2 "Alice" (Some 3)
        ]

        let missing = Scores.missingPairs beers tasters scores

        Assert.Equal(9, missing.Length)
        Assert.DoesNotContain((1, "Alice"), missing)
        Assert.DoesNotContain((1, "Bob"), missing)
        Assert.DoesNotContain((2, "Alice"), missing)
        Assert.Contains((2, "Bob"), missing)

    [<Fact>]
    let ``nothing is missing in a complete matrix`` () =
        let scores = [
            for beer in beers do
                for taster in tasters do
                    makeScore beer.Id taster.Name None
        ]

        Assert.Empty(Scores.missingPairs beers tasters scores)

    [<Fact>]
    let ``scores for unknown beers or tasters are ignored`` () =
        let scores = [
            makeScore 99 "Alice" (Some 5)
            makeScore 1 "Zed" (Some 5)
        ]

        Assert.Equal(12, (Scores.missingPairs beers tasters scores).Length)

module ValueValidationTests =
    [<Theory>]
    [<InlineData(1)>]
    [<InlineData(5)>]
    [<InlineData(10)>]
    let ``values 1 to 10 are valid`` (value: int) =
        Assert.True(Scores.isValidValue (Some value))

    [<Theory>]
    [<InlineData(0)>]
    [<InlineData(-1)>]
    [<InlineData(11)>]
    let ``values outside 1 to 10 are invalid`` (value: int) =
        Assert.False(Scores.isValidValue (Some value))

    [<Fact>]
    let ``missing value is valid`` () = Assert.True(Scores.isValidValue None)

    [<Theory>]
    [<InlineData("")>]
    [<InlineData("  ")>]
    let ``empty input clears the score`` (input: string) =
        Assert.Equal(Ok None, Scores.parseValue input)

    [<Fact>]
    let ``null input clears the score`` () =
        Assert.Equal(Ok None, Scores.parseValue null)

    [<Theory>]
    [<InlineData("1", 1)>]
    [<InlineData("7", 7)>]
    [<InlineData(" 10 ", 10)>]
    let ``numeric input in range is parsed`` (input: string) (expected: int) =
        Assert.Equal(Ok(Some expected), Scores.parseValue input)

    [<Theory>]
    [<InlineData("0")>]
    [<InlineData("11")>]
    [<InlineData("abc")>]
    [<InlineData("6.5")>]
    let ``invalid input is rejected`` (input: string) =
        Assert.True(Result.isError (Scores.parseValue input))
