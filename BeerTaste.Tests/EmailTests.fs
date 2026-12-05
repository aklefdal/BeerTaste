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

module ResultsRecipientsTests =
    let taster name email = {
        Name = name
        Email = email
        BirthYear = None
        Token = None
    }

    [<Fact>]
    let ``resultsRecipients keeps tasters with an email address in order`` () =
        let tasters = [
            taster "Ola" (Some "ola@example.com")
            taster "Kari" None
            taster "Per" (Some "per@example.com")
            taster "Nils" (Some "   ")
        ]

        let recipients =
            Email.resultsRecipients tasters
            |> List.map (fun (t, email) -> t.Name, email)

        Assert.Equal<(string * string) list>(
            [
                "Ola", "ola@example.com"
                "Per", "per@example.com"
            ],
            recipients
        )

    [<Fact>]
    let ``resultsRecipients does not need a token and trims the email`` () =
        let _, email =
            Email.resultsRecipients [
                taster "Ola" (Some " ola@example.com ")
            ]
            |> List.exactlyOne

        Assert.Equal("ola@example.com", email)

module AdminSenderTests =
    [<Fact>]
    let ``adminSender with a name is Named, trimmed`` () =
        Assert.Equal(
            Named("Kari Nordmann", "kari@example.com"),
            Email.adminSender " Kari Nordmann " " kari@example.com "
        )

    [<Theory>]
    [<InlineData("")>]
    [<InlineData("   ")>]
    [<InlineData(null)>]
    let ``adminSender without a name is EmailOnly`` (name: string) =
        Assert.Equal(EmailOnly "kari@example.com", Email.adminSender name "kari@example.com")

module ReplyToTests =
    let config = {
        SmtpServer = "smtp.example.com"
        SmtpPort = 587
        SmtpUsername = "user"
        SmtpPassword = "secret"
        FromEmail = "noreply@example.com"
        FromName = "BeerTaste"
    }

    let message replyTo = {
        To = "per@example.com"
        ToName = "Per"
        Subject = "Results"
        Body = "Hello"
        ReplyTo = replyTo
    }

    [<Fact>]
    let ``toMimeMessage sets Reply-To when given`` () =
        let mime = Email.toMimeMessage config (message (Some("Kari Nordmann", "kari@example.com")))
        let replyTo = mime.ReplyTo.Mailboxes |> Seq.exactlyOne

        Assert.Equal("kari@example.com", replyTo.Address)
        Assert.Equal("Kari Nordmann", replyTo.Name)
        Assert.Equal("noreply@example.com", (mime.From.Mailboxes |> Seq.exactlyOne).Address)

    [<Fact>]
    let ``toMimeMessage has no Reply-To when not given`` () =
        let mime = Email.toMimeMessage config (message None)
        Assert.Empty(mime.ReplyTo)
