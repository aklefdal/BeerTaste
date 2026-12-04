namespace BeerTaste.Common

open System
open System.Globalization
open System.Threading.Tasks
open Azure
open Azure.Data.Tables

/// <summary>
/// Represents a beer with all its properties including pricing and alcohol content.
/// Includes computed properties for price per liter and alcohol per price unit.
/// </summary>
type Beer = {
    /// Unique identifier for the beer within a tasting event
    Id: int
    /// Name of the beer
    Name: string
    /// Type/style of beer (e.g., IPA, Stout, Lager)
    BeerType: string
    /// Country or region of origin
    Origin: string
    /// Brewery or producer name
    Producer: string
    /// Alcohol by volume as a percentage (e.g., 5.5 for 5.5%)
    ABV: float
    /// Volume in liters
    Volume: float
    /// Price in local currency
    Price: float
    /// Packaging type (e.g., Bottle, Can)
    Packaging: string
} with
    /// Calculated price per liter
    member this.PricePerLiter = this.Price / this.Volume

    /// Calculated centiliters of pure alcohol per unit of currency (value for money metric).
    /// Always finite: alcohol-free beers give 0, and so does a beer without a price (to avoid dividing by zero).
    member this.AlcoholPerPrice =
        if this.PricePerLiter > 0.0 then
            this.ABV / this.PricePerLiter
        else
            0.0

/// The raw strings of a beer form (admin edit or add), before validation.
type BeerInput = {
    Name: string
    BeerType: string
    Origin: string
    Producer: string
    ABV: string
    Volume: string
    Price: string
    Packaging: string
}

/// A text field of a beer that has a maximum length.
type BeerTextField =
    | NameField
    | BeerTypeField
    | OriginField
    | ProducerField
    | PackagingField

/// Why a submitted beer field was rejected.
type BeerFieldError =
    | BeerNameMissing
    | BeerFieldTooLong of BeerTextField
    | AbvInvalid
    | VolumeInvalid
    | PriceInvalid

/// Why a single-beer write was refused.
type BeerWriteError =
    /// A beer with the id already exists (two admins added a beer at the same time)
    | BeerIdTaken
    /// The beer to change does not exist (any more)
    | BeerNotFound

/// <summary>
/// Azure Table Storage operations for beer data.
/// Handles conversion between Beer domain type and TableEntity, and provides CRUD operations.
/// </summary>
module Beers =
    [<Literal>]
    let MaxTextLength = 100

    /// Parses a decimal number written with a comma or a period as decimal separator (invariant culture).
    /// Thousands separators, exponents and non-finite values are rejected.
    let parseDecimal (input: string) : float option =
        match input |> Option.ofObj |> Option.map _.Trim() with
        | None
        | Some "" -> None
        | Some text ->
            match
                Double.TryParse(
                    text.Replace(',', '.'),
                    NumberStyles.AllowLeadingSign
                    ||| NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture
                )
            with
            | true, value when Double.IsFinite value -> Some value
            | _ -> None

    /// Validates a beer form. The name is required; name, type, origin, producer and packaging have at most
    /// 100 characters; ABV is 0–100, volume above 0 and at most 100 liters, price 0 or more.
    /// Text is trimmed and every error is collected.
    let validateBeer (id: int) (input: BeerInput) : Result<Beer, BeerFieldError list> =
        let text (value: string) =
            value
            |> Option.ofObj
            |> Option.map _.Trim()
            |> Option.defaultValue ""

        let name = text input.Name
        let beerType = text input.BeerType
        let origin = text input.Origin
        let producer = text input.Producer
        let packaging = text input.Packaging

        let abv =
            parseDecimal input.ABV
            |> Option.filter (fun v -> v >= 0.0 && v <= 100.0)

        let volume =
            parseDecimal input.Volume
            |> Option.filter (fun v -> v > 0.0 && v <= 100.0)

        let price =
            parseDecimal input.Price
            |> Option.filter (fun v -> v >= 0.0)

        let errors = [
            if name = "" then
                BeerNameMissing
            for value, field in
                [
                    name, NameField
                    beerType, BeerTypeField
                    origin, OriginField
                    producer, ProducerField
                    packaging, PackagingField
                ] do
                if value.Length > MaxTextLength then
                    BeerFieldTooLong field
            if abv.IsNone then
                AbvInvalid
            if volume.IsNone then
                VolumeInvalid
            if price.IsNone then
                PriceInvalid
        ]

        match errors, abv, volume, price with
        | [], Some abv, Some volume, Some price ->
            Ok {
                Id = id
                Name = name
                BeerType = beerType
                Origin = origin
                Producer = producer
                ABV = abv
                Volume = volume
                Price = price
                Packaging = packaging
            }
        | _ -> Error errors

    /// The id for a new beer: one higher than the highest id, or 1 when there are no beers.
    /// Ids of removed beers are never reused while a higher id exists.
    let nextBeerId (beers: Beer list) : int =
        match beers with
        | [] -> 1
        | _ -> (beers |> List.map _.Id |> List.max) + 1

    /// <summary>Converts a Beer domain object to an Azure TableEntity for storage.</summary>
    /// <param name="beerTasteGuid">The partition key (BeerTaste event GUID as string)</param>
    /// <param name="beer">The Beer to convert</param>
    /// <returns>A TableEntity ready for Azure Table Storage</returns>
    let beerToEntity (beerTasteGuid: string) (beer: Beer) =
        let entity = TableEntity(beerTasteGuid, beer.Id.ToString())
        entity.Add("Name", beer.Name)
        entity.Add("BeerType", beer.BeerType)
        entity.Add("Origin", beer.Origin)
        entity.Add("Producer", beer.Producer)
        entity.Add("ABV", beer.ABV)
        entity.Add("Volume", beer.Volume)
        entity.Add("Price", beer.Price)
        entity.Add("Packaging", beer.Packaging)
        entity

    let getNonNullString (e: TableEntity) (propertyName: string) : string =
        match e.GetString(propertyName) |> Option.ofObj with
        | Some value -> value
        | None -> failwithf $"Property %s{propertyName} is null"

    let getNonNullFloat (e: TableEntity) (propertyName: string) : float =
        match e.GetDouble(propertyName) |> Option.ofNullable with
        | Some value -> value
        | None -> failwithf $"Property %s{propertyName} is null"

    let entityToBeer (entity: TableEntity) : Beer = {
        Id = int (entity :> ITableEntity).RowKey
        Name = getNonNullString entity "Name"
        BeerType = getNonNullString entity "BeerType"
        Origin = getNonNullString entity "Origin"
        Producer = getNonNullString entity "Producer"
        ABV = getNonNullFloat entity "ABV"
        Volume = getNonNullFloat entity "Volume"
        Price = getNonNullFloat entity "Price"
        Packaging = getNonNullString entity "Packaging"
    }

    let fetchBeers (storage: BeerTasteTableStorage) (beerTasteGuid: string) : Beer list =
        storage.BeersTableClient.Query<TableEntity>(filter = $"PartitionKey eq '{beerTasteGuid}'")
        |> Seq.map entityToBeer
        |> Seq.toList
        |> List.sortBy _.Id

    let deleteBeersForBeerTaste (beersTable: TableClient) (beerTasteGuid: string) : Task =
        task {
            let deleteTasks =
                beersTable.Query<TableEntity>(filter = $"PartitionKey eq '{beerTasteGuid}'")
                |> Seq.map (fun e -> beersTable.DeleteEntityAsync(e.PartitionKey, e.RowKey) :> Task)
                |> Seq.toArray

            do! Task.WhenAll(deleteTasks)
        }

    let addBeers (beersTable: TableClient) (beerTasteGuid: string) (beers: Beer list) : Task =
        beers
        |> List.map (beerToEntity beerTasteGuid)
        |> Storage.addEntitiesBatch beersTable

    /// Adds one beer (insert only). Fails with BeerIdTaken when a beer with the id already exists.
    let addBeer
        (storage: BeerTasteTableStorage)
        (beerTasteGuid: string)
        (beer: Beer)
        : Task<Result<Beer, BeerWriteError>> =
        task {
            try
                let! _ = storage.BeersTableClient.AddEntityAsync(beerToEntity beerTasteGuid beer)
                return Ok beer
            with :? RequestFailedException as ex when ex.Status = 409 ->
                return Error BeerIdTaken
        }

    /// Replaces the details of an existing beer, keeping its id. Fails with BeerNotFound when it is gone.
    let updateBeer
        (storage: BeerTasteTableStorage)
        (beerTasteGuid: string)
        (beer: Beer)
        : Task<Result<Beer, BeerWriteError>> =
        task {
            try
                let! _ =
                    storage.BeersTableClient.UpdateEntityAsync(
                        beerToEntity beerTasteGuid beer,
                        ETag.All,
                        TableUpdateMode.Replace
                    )

                return Ok beer
            with :? RequestFailedException as ex when ex.Status = 404 ->
                return Error BeerNotFound
        }

    /// Removes one beer. Only used in Setup, when the beer has no score rows yet. Removing a missing beer is a no-op.
    let removeBeer (storage: BeerTasteTableStorage) (beerTasteGuid: string) (beerId: int) : Task =
        task {
            try
                let! _ = storage.BeersTableClient.DeleteEntityAsync(beerTasteGuid, string beerId, ETag.All)
                ()
            with :? RequestFailedException as ex when ex.Status = 404 ->
                ()
        }
