module BeerTaste.Tests.TastersTests

open System
open Azure.Data.Tables
open Xunit
open BeerTaste.Common
open BeerTaste.Tests.TestHelpers

let withToken token (taster: Taster) = { taster with Token = Some token }

/// Deterministic token generator for tests: "new-1", "new-2", ...
let counter () =
    let mutable n = 0

    fun () ->
        n <- n + 1
        $"new-{n}"

module EntityTests =
    [<Fact>]
    let ``taster with token survives entity round-trip`` () =
        let taster = {
            Name = "Ola"
            Email = Some "ola@example.com"
            BirthYear = Some 1970
            Token = Some(TasterTokens.newToken ())
        }

        let roundTripped =
            taster
            |> Tasters.tasterToEntity (Guid.NewGuid().ToString())
            |> Tasters.entityToTaster

        Assert.Equal(taster, roundTripped)

    [<Fact>]
    let ``legacy taster entity without token has no token`` () =
        let entity = TableEntity(Guid.NewGuid().ToString(), "Kari")
        entity.Add("Email", "kari@example.com")
        entity.Add("BirthYear", 1980)

        let taster = Tasters.entityToTaster entity

        Assert.Equal(None, taster.Token)
        Assert.Equal("Kari", taster.Name)
        Assert.Equal(Some 1980, taster.BirthYear)

module TokenTests =
    [<Fact>]
    let ``new tokens are 32 hex chars and distinct`` () =
        let tokens = List.init 1000 (fun _ -> TasterTokens.newToken ())

        Assert.All(tokens, (fun t -> Assert.True(TasterTokens.isWellFormed t)))
        Assert.Equal(1000, tokens |> List.distinct |> List.length)

    [<Theory>]
    [<InlineData("")>]
    [<InlineData("abc")>]
    [<InlineData("0123456789ABCDEF0123456789ABCDEF")>]
    [<InlineData("0123456789abcdef0123456789abcdeg")>]
    [<InlineData("0123456789abcdef0123456789abcdef0")>]
    [<InlineData("' or PartitionKey ne '")>]
    let ``malformed tokens are rejected`` (token: string) =
        Assert.False(TasterTokens.isWellFormed token)

    [<Fact>]
    let ``null token is rejected`` () =
        Assert.False(TasterTokens.isWellFormed null)

module AssignTokensTests =
    [<Fact>]
    let ``unchanged name keeps its token`` () =
        let existing = [
            makeTaster "Ola" None |> withToken "ola-token"
        ]

        let incoming = [ makeTaster "Ola" (Some 1970) ]

        let result = Tasters.assignTokens existing incoming (counter ())

        Assert.Equal<Taster list>(
            [
                makeTaster "Ola" (Some 1970)
                |> withToken "ola-token"
            ],
            result
        )

    [<Fact>]
    let ``new name gets a new token`` () =
        let existing = [
            makeTaster "Ola" None |> withToken "ola-token"
        ]

        let incoming = [
            makeTaster "Ola" None
            makeTaster "Kari" None
        ]

        let result = Tasters.assignTokens existing incoming (counter ())

        Assert.Equal<Taster list>(
            [
                makeTaster "Ola" None |> withToken "ola-token"
                makeTaster "Kari" None |> withToken "new-1"
            ],
            result
        )

    [<Fact>]
    let ``removed name is dropped`` () =
        let existing = [
            makeTaster "Ola" None |> withToken "ola-token"
            makeTaster "Per" None |> withToken "per-token"
        ]

        let incoming = [ makeTaster "Ola" None ]

        let result = Tasters.assignTokens existing incoming (counter ())

        Assert.Equal<Taster list>(
            [
                makeTaster "Ola" None |> withToken "ola-token"
            ],
            result
        )

    [<Fact>]
    let ``legacy taster without token gets one`` () =
        let existing = [ makeTaster "Ola" None ]
        let incoming = [ makeTaster "Ola" None ]

        let result = Tasters.assignTokens existing incoming (counter ())

        Assert.Equal<Taster list>(
            [
                makeTaster "Ola" None |> withToken "new-1"
            ],
            result
        )

    [<Fact>]
    let ``all tasters get tokens when there are no existing tasters`` () =
        let incoming = [
            makeTaster "A" None
            makeTaster "B" None
            makeTaster "C" None
        ]

        let result = Tasters.assignTokens [] incoming (counter ())

        Assert.Equal<string option list>(
            [
                Some "new-1"
                Some "new-2"
                Some "new-3"
            ],
            result |> List.map _.Token
        )

    [<Fact>]
    let ``incoming token is ignored in favour of the stored one`` () =
        let existing = [
            makeTaster "Ola" None |> withToken "ola-token"
        ]

        let incoming = [
            makeTaster "Ola" None |> withToken "forged"
        ]

        let result = Tasters.assignTokens existing incoming (counter ())

        Assert.Equal(Some "ola-token", result.Head.Token)

module ValidationTests =
    let year = 2026

    [<Fact>]
    let ``name is trimmed`` () =
        Assert.Equal(Ok "Kari", Tasters.validateName "  Kari  ")

    [<Theory>]
    [<InlineData("")>]
    [<InlineData("   ")>]
    let ``empty name is missing`` (name: string) =
        Assert.Equal(Error NameMissing, Tasters.validateName name)

    [<Fact>]
    let ``null name is missing`` () =
        Assert.Equal(Error NameMissing, Tasters.validateName null)

    [<Fact>]
    let ``name of 40 characters is accepted and 41 is too long`` () =
        Assert.Equal(Ok(String('a', 40)), Tasters.validateName (String('a', 40)))
        Assert.Equal(Error NameTooLong, Tasters.validateName (String('a', 41)))

    [<Fact>]
    let ``length is counted after trimming`` () =
        Assert.Equal(Ok(String('a', 40)), Tasters.validateName ("  " + String('a', 40) + "  "))

    [<Theory>]
    [<InlineData("Ola|Nordmann")>]
    [<InlineData("Ola/Nordmann")>]
    [<InlineData("Ola\\Nordmann")>]
    [<InlineData("Ola#1")>]
    [<InlineData("Ola?")>]
    [<InlineData("Ola\tNordmann")>]
    [<InlineData("Ola\u0007x")>]
    [<InlineData("Ola\u0085Nordmann")>]
    let ``forbidden characters are rejected`` (name: string) =
        Assert.Equal(Error NameInvalidCharacters, Tasters.validateName name)

    [<Fact>]
    let ``ordinary names with spaces, dots and letters are accepted`` () =
        Assert.Equal(Ok "Per H.", Tasters.validateName "Per H.")
        Assert.Equal(Ok "Åse Ødegård-Æsøy", Tasters.validateName "Åse Ødegård-Æsøy")

    [<Fact>]
    let ``email is trimmed`` () =
        Assert.Equal(Ok "kari@example.com", Tasters.validateEmail " kari@example.com ")

    [<Fact>]
    let ``empty email is missing`` () =
        Assert.Equal(Error EmailMissing, Tasters.validateEmail "  ")

    [<Theory>]
    [<InlineData("kari")>]
    [<InlineData("kari@")>]
    [<InlineData("@example.com")>]
    [<InlineData("kari@example")>]
    [<InlineData("kari@example.")>]
    [<InlineData("kari@@example.com")>]
    [<InlineData("kari nordmann@example.com")>]
    let ``badly shaped email is invalid`` (email: string) =
        Assert.Equal(Error EmailInvalid, Tasters.validateEmail email)

    [<Fact>]
    let ``birth years 1900 and the current year are accepted`` () =
        Assert.Equal(Ok 1900, Tasters.validateBirthYear year "1900")
        Assert.Equal(Ok year, Tasters.validateBirthYear year (string year))
        Assert.Equal(Ok 1985, Tasters.validateBirthYear year " 1985 ")

    [<Theory>]
    [<InlineData("1899")>]
    [<InlineData("2027")>]
    [<InlineData("3025")>]
    [<InlineData("-1985")>]
    [<InlineData("+1985")>]
    [<InlineData("1985.0")>]
    [<InlineData("nineteen")>]
    let ``other birth years are invalid`` (input: string) =
        Assert.Equal(Error BirthYearInvalid, Tasters.validateBirthYear year input)

    [<Fact>]
    let ``empty birth year is missing`` () =
        Assert.Equal(Error BirthYearMissing, Tasters.validateBirthYear year "")

    [<Fact>]
    let ``valid signup gives a taster without token`` () =
        Assert.Equal(
            Ok {
                Name = "Kari"
                Email = Some "kari@example.com"
                BirthYear = Some 1985
                Token = None
            },
            Tasters.validateSignup year " Kari " "kari@example.com" "1985"
        )

    [<Fact>]
    let ``signup requires every field and reports all errors`` () =
        Assert.Equal(
            Error [
                NameMissing
                EmailMissing
                BirthYearMissing
            ],
            Tasters.validateSignup year "" "" ""
        )

    [<Fact>]
    let ``signup reports only the invalid fields`` () =
        Assert.Equal(Error [ EmailMissing ], Tasters.validateSignup year "Kari" "" "1985")

    [<Fact>]
    let ``details allow empty email and birth year`` () =
        Assert.Equal(Ok(makeTaster "Kari" None), Tasters.validateDetails year "Kari" " " "")

    [<Fact>]
    let ``details reject given but invalid email and birth year`` () =
        Assert.Equal(Error [ EmailInvalid; BirthYearInvalid ], Tasters.validateDetails year "Kari" "kari@" "3025")

    [<Fact>]
    let ``details still require a name`` () =
        Assert.Equal(Error [ NameMissing ], Tasters.validateDetails year "" "" "")

module LookupTests =
    let tasters = [
        {
            makeTaster "Ola" None with
                Email = Some "Ola@Example.com"
        }
        makeTaster "Kari" None
    ]

    [<Fact>]
    let ``nameTaken ignores case and surrounding spaces`` () =
        Assert.True(Tasters.nameTaken tasters " ola ")
        Assert.True(Tasters.nameTaken tasters "KARI")

    [<Fact>]
    let ``nameTaken is false for a new name`` () =
        Assert.False(Tasters.nameTaken tasters "Olav")

    [<Fact>]
    let ``findByEmail ignores case and surrounding spaces`` () =
        Assert.Equal(
            Some "Ola",
            Tasters.findByEmail tasters " ola@example.COM "
            |> Option.map _.Name
        )

    [<Fact>]
    let ``findByEmail finds nothing for unknown or empty email`` () =
        Assert.Equal(None, Tasters.findByEmail tasters "per@example.com")
        Assert.Equal(None, Tasters.findByEmail tasters "")

module AdminValidationTests =
    let year = 2026

    let tasters = [
        {
            makeTaster "Ola" None with
                Email = Some "Ola@Example.com"
        }
        {
            makeTaster "Kari" (Some 1985) with
                Email = Some "kari@example.com"
        }
    ]

    [<Fact>]
    let ``valid edit gives the trimmed details`` () =
        Assert.Equal(
            Ok {
                makeTaster "Kari N." (Some 1986) with
                    Email = Some "kari@example.no"
            },
            Tasters.validateAdminEdit year tasters "Kari" " Kari N. " "kari@example.no" "1986"
        )

    [<Fact>]
    let ``edit refuses a name taken by another taster, case-insensitively`` () =
        Assert.Equal(Error [ NameAlreadyTaken ], Tasters.validateAdminEdit year tasters "Kari" " ola " "" "")

    [<Fact>]
    let ``edit allows renaming to one's own name in another case`` () =
        Assert.Equal(Ok(makeTaster "KARI" None), Tasters.validateAdminEdit year tasters "Kari" "KARI" "" "")

    [<Fact>]
    let ``edit allows empty email and birth year`` () =
        Assert.Equal(Ok(makeTaster "Kari" None), Tasters.validateAdminEdit year tasters "Kari" "Kari" " " "")

    [<Fact>]
    let ``edit does not check email uniqueness`` () =
        Assert.Equal(
            Ok {
                makeTaster "Kari" None with
                    Email = Some "ola@example.com"
            },
            Tasters.validateAdminEdit year tasters "Kari" "Kari" "ola@example.com" ""
        )

    [<Fact>]
    let ``edit rejects invalid email and birth year`` () =
        Assert.Equal(
            Error [
                Field EmailInvalid
                Field BirthYearInvalid
            ],
            Tasters.validateAdminEdit year tasters "Kari" "Kari" "kari@" "3025"
        )

    [<Fact>]
    let ``edit collects a taken name together with field errors`` () =
        Assert.Equal(
            Error [
                NameAlreadyTaken
                Field BirthYearInvalid
            ],
            Tasters.validateAdminEdit year tasters "Kari" "Ola" "" "abc"
        )

    [<Fact>]
    let ``valid add without email and birth year`` () =
        Assert.Equal(Ok(makeTaster "Per" None), Tasters.validateAdminAdd year tasters "Per" "" "")

    [<Fact>]
    let ``valid add with email and birth year`` () =
        Assert.Equal(
            Ok {
                makeTaster "Per" (Some 1970) with
                    Email = Some "per@example.com"
            },
            Tasters.validateAdminAdd year tasters "Per" "per@example.com" "1970"
        )

    [<Fact>]
    let ``add refuses a taken name`` () =
        Assert.Equal(Error [ NameAlreadyTaken ], Tasters.validateAdminAdd year tasters "KARI" "" "")

    [<Fact>]
    let ``add refuses an email used by another taster, case-insensitively and trimmed`` () =
        Assert.Equal(Error [ EmailAlreadyUsed ], Tasters.validateAdminAdd year tasters "Per" " OLA@example.com " "")

    [<Fact>]
    let ``add collects several errors`` () =
        Assert.Equal(
            Error [
                Field NameMissing
                Field EmailInvalid
            ],
            Tasters.validateAdminAdd year tasters "" "not-an-email" ""
        )

module SingleTasterTests =
    [<Fact>]
    let ``new taster entity has a token, email and birth year`` () =
        let taster = {
            makeTaster "Kari" (Some 1985) with
                Email = Some "kari@example.com"
        }

        let entity =
            taster
            |> Tasters.withNewToken (counter ())
            |> Tasters.tasterToEntity "event-guid"

        Assert.Equal("event-guid", entity.PartitionKey)
        Assert.Equal("Kari", entity.RowKey)
        Assert.Equal("new-1", entity.GetString("Token"))
        Assert.Equal("kari@example.com", entity.GetString("Email"))
        Assert.Equal(Nullable 1985, entity.GetInt32("BirthYear"))

    [<Fact>]
    let ``edited taster keeps the stored token`` () =
        let existing =
            {
                makeTaster "Beerlover69" (Some 1980) with
                    Email = Some "per@example.com"
            }
            |> withToken "per-token"

        // A token submitted with the edit is never used
        let updated =
            {
                makeTaster "Per H." (Some 1981) with
                    Email = Some "per.h@example.com"
            }
            |> withToken "forged"

        let entity =
            Tasters.withDetails existing updated
            |> Tasters.tasterToEntity "event-guid"

        Assert.Equal("Per H.", entity.RowKey)
        Assert.Equal("per-token", entity.GetString("Token"))
        Assert.Equal("per.h@example.com", entity.GetString("Email"))
        Assert.Equal(Nullable 1981, entity.GetInt32("BirthYear"))
