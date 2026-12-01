module BeerTaste.Tests.BeerTests

open Xunit
open BeerTaste.Common
open BeerTaste.Tests.TestHelpers

module PricePerLiterTests =
    [<Fact>]
    let ``PricePerLiter divides price by volume`` () =
        let beer = makeBeer 1 "Lager" "BrewCo" 4.5 30.0
        // Volume defaults to 0.5 in makeBeer
        Assert.Equal(60.0, beer.PricePerLiter, 6)

    [<Fact>]
    let ``PricePerLiter scales correctly with different volume`` () =
        let beer = {
            makeBeer 1 "Lager" "BrewCo" 4.5 30.0 with
                Volume = 1.0
        }

        Assert.Equal(30.0, beer.PricePerLiter, 6)

    [<Fact>]
    let ``PricePerLiter scales correctly with higher price`` () =
        let beer = {
            makeBeer 1 "Stout" "DarkCo" 6.0 75.0 with
                Volume = 0.5
        }

        Assert.Equal(150.0, beer.PricePerLiter, 6)

module AlcoholPerPriceTests =
    [<Fact>]
    let ``AlcoholPerPrice equals ABV divided by PricePerLiter`` () =
        // makeBeer creates beer with Volume=0.5
        // PricePerLiter = 30.0/0.5 = 60.0
        // AlcoholPerPrice = 4.5 / 60.0 = 0.075 (cl pure alcohol per unit of currency)
        let beer = makeBeer 1 "Lager" "BrewCo" 4.5 30.0
        Assert.Equal(0.075, beer.AlcoholPerPrice, 6)

    [<Fact>]
    let ``AlcoholPerPrice is higher for stronger beer at same price`` () =
        let weakBeer = makeBeer 1 "Session" "BrewCo" 3.5 30.0
        let strongBeer = makeBeer 2 "IPA" "BrewCo" 7.0 30.0
        Assert.True(strongBeer.AlcoholPerPrice > weakBeer.AlcoholPerPrice)

    [<Fact>]
    let ``AlcoholPerPrice is higher for same-ABV beer at lower price`` () =
        let cheapBeer = makeBeer 1 "Basic" "BrewCo" 5.0 20.0
        let expensiveBeer = makeBeer 2 "Craft" "ArtCo" 5.0 50.0
        Assert.True(cheapBeer.AlcoholPerPrice > expensiveBeer.AlcoholPerPrice)

    [<Fact>]
    let ``AlcoholPerPrice is zero for alcohol-free beer`` () =
        let beer = makeBeer 1 "Alkoholfri" "BrewCo" 0.0 30.0
        Assert.Equal(0.0, beer.AlcoholPerPrice)

    [<Fact>]
    let ``AlcoholPerPrice is small but finite for low-alcohol beer`` () =
        let lowAlcohol = makeBeer 1 "Lettøl" "BrewCo" 0.5 30.0
        let lager = makeBeer 2 "Lager" "BrewCo" 4.5 30.0
        Assert.True(System.Double.IsFinite lowAlcohol.AlcoholPerPrice)
        Assert.True(lowAlcohol.AlcoholPerPrice > 0.0)
        Assert.True(lowAlcohol.AlcoholPerPrice < lager.AlcoholPerPrice)

    [<Fact>]
    let ``AlcoholPerPrice is zero for beer without price`` () =
        let beer = makeBeer 1 "Free" "BrewCo" 4.5 0.0
        Assert.Equal(0.0, beer.AlcoholPerPrice)
