module BeerTaste.Tests.EmailTests

open Xunit
open BeerTaste.Common
open BeerTaste.Tests.TestHelpers

module MaskEmailTests =
    [<Fact>]
    let ``maskEmail masks standard email`` () =
        let result = Email.maskEmail "hello@example.com"
        Assert.Equal("he**@**e.com", result)

    [<Fact>]
    let ``maskEmail masks email with short local part (1 char)`` () =
        let result = Email.maskEmail "a@example.com"
        Assert.Equal("a**@**e.com", result)

    [<Fact>]
    let ``maskEmail masks email with 2-char local part`` () =
        let result = Email.maskEmail "ab@example.com"
        Assert.Equal("ab**@**e.com", result)

    [<Fact>]
    let ``maskEmail keeps full domain when domain length is 5 or less`` () =
        let result = Email.maskEmail "test@ab.no"
        Assert.Equal("te**@**ab.no", result)

    [<Fact>]
    let ``maskEmail keeps last 5 chars of domain when longer`` () =
        let result = Email.maskEmail "test@longdomain.org"
        Assert.Equal("te**@**n.org", result)

    [<Fact>]
    let ``maskEmail returns original string when no at-sign present`` () =
        let result = Email.maskEmail "notAnEmail"
        Assert.Equal("notAnEmail", result)

    [<Fact>]
    let ``maskEmail handles multiple at-signs by returning original`` () =
        let result = Email.maskEmail "a@b@c"
        Assert.Equal("a@b@c", result)

module IsAdminTests =
    [<Fact>]
    let ``isAdmin returns true for known admin email`` () =
        let msg = {
            To = "aklefdal@gmail.com"
            ToName = "Alf"
            Subject = "s"
            Body = "b"
        }

        Assert.True(Email.isAdmin msg)

    [<Fact>]
    let ``isAdmin returns true for another admin email`` () =
        let msg = {
            To = "alf.kare@lefdal.cc"
            ToName = "Alf"
            Subject = "s"
            Body = "b"
        }

        Assert.True(Email.isAdmin msg)

    [<Fact>]
    let ``isAdmin returns false for non-admin email`` () =
        let msg = {
            To = "beer@taster.com"
            ToName = "Bob"
            Subject = "s"
            Body = "b"
        }

        Assert.False(Email.isAdmin msg)

    [<Fact>]
    let ``isAdmin is case-insensitive`` () =
        let msg = {
            To = "AKLEFDAL@GMAIL.COM"
            ToName = "Alf"
            Subject = "s"
            Body = "b"
        }

        Assert.True(Email.isAdmin msg)

module CreateBeerTasteResultsEmailTests =
    let makeTasterWithEmail name email = {
        Name = name
        Email = Some email
        BirthYear = None
        Token = None
    }

    [<Fact>]
    let ``createBeerTasteResultsEmail returns None when taster has no email`` () =
        let taster = makeTaster "Alice" None
        let result = Email.createBeerTasteResultsEmail "Ølsmaking" "https://example.com" taster
        Assert.True(result.IsNone)

    [<Fact>]
    let ``createBeerTasteResultsEmail returns Some when taster has email`` () =
        let taster = makeTasterWithEmail "Alice" "alice@example.com"
        let result = Email.createBeerTasteResultsEmail "Ølsmaking" "https://example.com" taster
        Assert.True(result.IsSome)

    [<Fact>]
    let ``createBeerTasteResultsEmail sets To field from taster email`` () =
        let taster = makeTasterWithEmail "Alice" "alice@example.com"
        let result = Email.createBeerTasteResultsEmail "Ølsmaking" "https://example.com" taster
        Assert.Equal("alice@example.com", result.Value.To)

    [<Fact>]
    let ``createBeerTasteResultsEmail sets ToName from taster name`` () =
        let taster = makeTasterWithEmail "Alice" "alice@example.com"
        let result = Email.createBeerTasteResultsEmail "Ølsmaking" "https://example.com" taster
        Assert.Equal("Alice", result.Value.ToName)

    [<Fact>]
    let ``createBeerTasteResultsEmail subject contains event name`` () =
        let taster = makeTasterWithEmail "Alice" "alice@example.com"
        let result = Email.createBeerTasteResultsEmail "Sommersmaking 2025" "https://example.com" taster
        Assert.Contains("Sommersmaking 2025", result.Value.Subject)

    [<Fact>]
    let ``createBeerTasteResultsEmail body contains taster name`` () =
        let taster = makeTasterWithEmail "Alice" "alice@example.com"
        let result = Email.createBeerTasteResultsEmail "Ølsmaking" "https://example.com" taster
        Assert.Contains("Alice", result.Value.Body)

    [<Fact>]
    let ``createBeerTasteResultsEmail body contains results URL`` () =
        let taster = makeTasterWithEmail "Alice" "alice@example.com"
        let result = Email.createBeerTasteResultsEmail "Ølsmaking" "https://results.example.com/event" taster
        Assert.Contains("https://results.example.com/event", result.Value.Body)

    [<Fact>]
    let ``createBeerTasteResultsEmail body contains event name`` () =
        let taster = makeTasterWithEmail "Alice" "alice@example.com"
        let result = Email.createBeerTasteResultsEmail "Sommersmaking 2025" "https://example.com" taster
        Assert.Contains("Sommersmaking 2025", result.Value.Body)

    [<Fact>]
    let ``createBeerTasteResultsEmail body has no leading whitespace on lines`` () =
        let taster = makeTasterWithEmail "Alice" "alice@example.com"
        let result = Email.createBeerTasteResultsEmail "Ølsmaking" "https://example.com" taster
        let lines = result.Value.Body.Split('\n')

        for line in lines do
            if line.Length > 0 then
                Assert.False(System.Char.IsWhiteSpace(line[0]), $"Line starts with whitespace: '{line}'")

module ConfigFromSettingsTests =
    [<Fact>]
    let ``configFromSettings returns config when all required settings are present`` () =
        let config =
            Email.configFromSettings "smtp.example.com" "587" "user" "secret" "from@example.com" "BeerTaste"

        Assert.Equal(
            Some {
                SmtpServer = "smtp.example.com"
                SmtpPort = 587
                SmtpUsername = "user"
                SmtpPassword = "secret"
                FromEmail = "from@example.com"
                FromName = "BeerTaste"
            },
            config
        )

    [<Fact>]
    let ``configFromSettings falls back to from-address when from-name is missing`` () =
        let config = Email.configFromSettings "smtp.example.com" "587" "user" "secret" "from@example.com" null

        Assert.Equal("from@example.com", config.Value.FromName)

    [<Theory>]
    [<InlineData(null, "587", "user", "secret", "from@example.com")>]
    [<InlineData("smtp.example.com", "", "user", "secret", "from@example.com")>]
    [<InlineData("smtp.example.com", "587", " ", "secret", "from@example.com")>]
    [<InlineData("smtp.example.com", "587", "user", null, "from@example.com")>]
    [<InlineData("smtp.example.com", "587", "user", "secret", "")>]
    [<InlineData("smtp.example.com", "not-a-port", "user", "secret", "from@example.com")>]
    let ``configFromSettings returns None when a required setting is missing or invalid``
        (server: string)
        (port: string)
        (username: string)
        (password: string)
        (fromEmail: string)
        =
        Assert.True((Email.configFromSettings server port username password fromEmail "Name").IsNone)

module ScoringLinkRecipientsTests =
    let taster name email token = {
        Name = name
        Email = email
        BirthYear = None
        Token = token
    }

    [<Fact>]
    let ``scoringLinkRecipients keeps only tasters with both email and token`` () =
        let tasters = [
            taster "Ola" (Some "ola@example.com") (Some "token-ola")
            taster "Kari" None (Some "token-kari")
            taster "Per" (Some "per@example.com") None
            taster "Nils" (Some "  ") (Some "token-nils")
        ]

        let recipients =
            Email.scoringLinkRecipients tasters
            |> List.map (fun (t, email, token) -> t.Name, email, token)

        Assert.Equal<(string * string * string) list>(
            [
                "Ola", "ola@example.com", "token-ola"
            ],
            recipients
        )

    [<Fact>]
    let ``scoringLinkRecipients trims the email address`` () =
        let recipients =
            Email.scoringLinkRecipients [
                taster "Ola" (Some " ola@example.com ") (Some "t")
            ]

        let _, email, _ = List.exactlyOne recipients
        Assert.Equal("ola@example.com", email)

module TextToHtmlTests =
    [<Fact>]
    let ``textToHtml turns a URL into a clickable link`` () =
        let html =
            Email.textToHtml
                "Your link:\n\nhttps://beertaste.azurewebsites.net/score/000b830c9ff14443869896b506d16669\n"

        Assert.Contains(
            """<a href="https://beertaste.azurewebsites.net/score/000b830c9ff14443869896b506d16669">https://beertaste.azurewebsites.net/score/000b830c9ff14443869896b506d16669</a>""",
            html
        )

    [<Fact>]
    let ``textToHtml splits paragraphs on blank lines and keeps single line breaks`` () =
        let html = Email.textToHtml "Hi Ola,\n\nLine one\nLine two\n\nCheers!\n"
        Assert.Contains("<p>Hi Ola,</p>", html)
        Assert.Contains("<p>Line one<br>Line two</p>", html)
        Assert.Contains("<p>Cheers!</p>", html)

    [<Fact>]
    let ``textToHtml HTML-encodes the text`` () =
        let html = Email.textToHtml "Hi <b>Ola</b> & \"friends\""
        Assert.DoesNotContain("<b>", html)
        Assert.Contains("&lt;b&gt;Ola&lt;/b&gt; &amp; &quot;friends&quot;", html)

    [<Fact>]
    let ``textToHtml handles Windows line endings`` () =
        let html = Email.textToHtml "First\r\n\r\nSecond"
        Assert.Contains("<p>First</p>", html)
        Assert.Contains("<p>Second</p>", html)
