module BeerTaste.Tests.BeersTests

open System
open Xunit
open BeerTaste.Common
open BeerTaste.Tests.TestHelpers

let validInput: BeerInput = {
    Name = "Nøgne Ø Porter"
    BeerType = "Porter"
    Origin = "Norway"
    Producer = "Nøgne Ø"
    ABV = "7"
    Volume = "0.5"
    Price = "89.90"
    Packaging = "Bottle"
}

let errorsOf (result: Result<Beer, BeerFieldError list>) =
    match result with
    | Ok _ -> []
    | Error errors -> errors

module ParseDecimalTests =
    [<Fact>]
    let ``comma and period are both decimal separators`` () =
        Assert.Equal(Some 6.5, Beers.parseDecimal "6,5")
        Assert.Equal(Some 6.5, Beers.parseDecimal "6.5")

    [<Fact>]
    let ``whole numbers and surrounding spaces are accepted`` () =
        Assert.Equal(Some 42.0, Beers.parseDecimal " 42 ")

    [<Fact>]
    let ``empty, text, thousands separators and non-finite values are rejected`` () =
        for input in
            [
                ""
                "  "
                "abc"
                "1,000.5"
                "NaN"
                "Infinity"
                "1e3"
            ] do
            Assert.Equal(None, Beers.parseDecimal input)

module ValidateBeerTests =
    [<Fact>]
    let ``valid input gives a trimmed beer with the given id`` () =
        let result =
            Beers.validateBeer 9 {
                validInput with
                    Name = "  Nøgne Ø Porter "
                    ABV = "6,5"
                    Volume = "0,33"
            }

        match result with
        | Ok beer ->
            Assert.Equal(9, beer.Id)
            Assert.Equal("Nøgne Ø Porter", beer.Name)
            Assert.Equal(6.5, beer.ABV)
            Assert.Equal(0.33, beer.Volume)
            Assert.Equal(89.9, beer.Price)
        | Error errors -> failwith $"Unexpected errors %A{errors}"

    [<Fact>]
    let ``optional text fields may be empty`` () =
        let result =
            Beers.validateBeer 1 {
                validInput with
                    BeerType = ""
                    Origin = ""
                    Producer = ""
                    Packaging = ""
            }

        Assert.Equal<BeerFieldError list>([], errorsOf result)

    [<Fact>]
    let ``empty name is missing`` () =
        Assert.Equal<BeerFieldError list>(
            [ BeerNameMissing ],
            errorsOf (Beers.validateBeer 1 { validInput with Name = "   " })
        )

    [<Fact>]
    let ``101-character name is too long`` () =
        Assert.Equal<BeerFieldError list>(
            [ BeerFieldTooLong NameField ],
            errorsOf (
                Beers.validateBeer 1 {
                    validInput with
                        Name = String('a', 101)
                }
            )
        )

    [<Fact>]
    let ``101-character producer is too long`` () =
        Assert.Equal<BeerFieldError list>(
            [ BeerFieldTooLong ProducerField ],
            errorsOf (
                Beers.validateBeer 1 {
                    validInput with
                        Producer = String('a', 101)
                }
            )
        )

    [<Theory>]
    [<InlineData("-1", false)>]
    [<InlineData("0", true)>]
    [<InlineData("100", true)>]
    [<InlineData("101", false)>]
    let ``ABV is from 0 to 100`` (abv: string) (valid: bool) =
        let expected = if valid then [] else [ AbvInvalid ]
        Assert.Equal<BeerFieldError list>(expected, errorsOf (Beers.validateBeer 1 { validInput with ABV = abv }))

    [<Theory>]
    [<InlineData("0", false)>]
    [<InlineData("0.33", true)>]
    [<InlineData("100", true)>]
    [<InlineData("100,5", false)>]
    let ``volume is above 0 and at most 100`` (volume: string) (valid: bool) =
        let expected = if valid then [] else [ VolumeInvalid ]
        Assert.Equal<BeerFieldError list>(expected, errorsOf (Beers.validateBeer 1 { validInput with Volume = volume }))

    [<Fact>]
    let ``negative price is invalid and zero is allowed`` () =
        Assert.Equal<BeerFieldError list>(
            [ PriceInvalid ],
            errorsOf (Beers.validateBeer 1 { validInput with Price = "-1" })
        )

        Assert.Equal<BeerFieldError list>([], errorsOf (Beers.validateBeer 1 { validInput with Price = "0" }))

    [<Fact>]
    let ``every error is collected`` () =
        let input = {
            validInput with
                Name = ""
                Origin = String('a', 101)
                ABV = "x"
                Volume = ""
                Price = "-5"
        }

        Assert.Equal<BeerFieldError list>(
            [
                BeerNameMissing
                BeerFieldTooLong OriginField
                AbvInvalid
                VolumeInvalid
                PriceInvalid
            ],
            errorsOf (Beers.validateBeer 1 input)
        )

module NextBeerIdTests =
    [<Fact>]
    let ``first beer gets id 1`` () = Assert.Equal(1, Beers.nextBeerId [])

    [<Fact>]
    let ``next id is one above the highest, gaps are not filled`` () =
        let beers =
            [ 1; 2; 8 ]
            |> List.map (fun id -> makeBeer id "Beer" "BrewCo" 5.0 30.0)

        Assert.Equal(9, Beers.nextBeerId beers)

module EntityTests =
    [<Fact>]
    let ``beer with empty optional strings round-trips through entity`` () =
        let beer = {
            makeBeer 3 "Mystery" "" 5.0 0.0 with
                BeerType = ""
                Origin = ""
                Packaging = ""
        }

        Assert.Equal(
            beer,
            beer
            |> Beers.beerToEntity "guid"
            |> Beers.entityToBeer
        )
