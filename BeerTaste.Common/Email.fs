namespace BeerTaste.Common

open System.Collections.Generic
open System.Threading.Tasks
open MailKit.Net.Smtp
open MailKit.Security
open MimeKit

type EmailConfiguration = {
    SmtpServer: string
    SmtpPort: int
    SmtpUsername: string
    SmtpPassword: string
    FromEmail: string
    FromName: string
}

type EmailMessage = {
    To: string
    ToName: string
    Subject: string
    Body: string
    /// Reply-To as (name, address); None = replies go to the From address.
    ReplyTo: (string * string) option
}

/// The admin who sent an email, as named in the email body.
type AdminSender =
    | Named of name: string * email: string
    | EmailOnly of email: string

module Email =
    /// The sender of an admin email: named if the admin has a (non-blank) name, otherwise only the email.
    let adminSender (name: string) (email: string) : AdminSender =
        let email = email.Trim()

        match name |> Option.ofObj |> Option.map _.Trim() with
        | Some name when name <> "" -> Named(name, email)
        | _ -> EmailOnly email

    let maskEmail (email: string) =
        match email.Split '@' with
        | [| local; domain |] ->
            let maskedLocal =
                if local.Length <= 2 then
                    local + "**"
                else
                    local.Substring(0, 2) + "**"

            let keepDomain =
                if domain.Length <= 5 then
                    domain
                else
                    domain.Substring(domain.Length - 5)

            $"%s{maskedLocal}@**%s{keepDomain}"

        | _ -> email

    let private urlPattern =
        System.Text.RegularExpressions.Regex(
            @"https?://[^\s<>""']+",
            System.Text.RegularExpressions.RegexOptions.Compiled
        )

    /// Converts a plain-text email body to simple HTML, so mail clients show a clickable link:
    /// text is HTML-encoded, http(s) URLs become links, blank lines separate paragraphs and
    /// single line breaks become <br>.
    let textToHtml (text: string) : string =
        let lineToHtml (line: string) =
            urlPattern.Replace(
                System.Net.WebUtility.HtmlEncode line,
                (fun m -> $"""<a href="{m.Value}">{m.Value}</a>""")
            )

        let paragraphs =
            text.Replace("\r\n", "\n").Split("\n\n")
            |> Array.map _.Trim('\n')
            |> Array.filter (System.String.IsNullOrWhiteSpace >> not)
            |> Array.map (fun paragraph ->
                let lines = paragraph.Split('\n') |> Array.map lineToHtml
                $"""<p>{String.concat "<br>" lines}</p>""")

        "<!DOCTYPE html><html><head><meta charset=\"utf-8\"></head>"
        + "<body style=\"font-family: sans-serif; font-size: 16px; line-height: 1.5;\">"
        + String.concat "\n" paragraphs
        + "</body></html>"

    /// The message as plain text plus an HTML alternative (same content, with clickable links).
    let toMimeMessage (config: EmailConfiguration) (message: EmailMessage) : MimeMessage =
        let mimeMessage = new MimeMessage()
        mimeMessage.From.Add(MailboxAddress(config.FromName, config.FromEmail))
        mimeMessage.To.Add(MailboxAddress(message.ToName, message.To))

        match message.ReplyTo with
        | Some(name, address) -> mimeMessage.ReplyTo.Add(MailboxAddress(name, address))
        | None -> ()

        mimeMessage.Subject <- message.Subject
        let body = BodyBuilder(TextBody = message.Body, HtmlBody = textToHtml message.Body)
        mimeMessage.Body <- body.ToMessageBody()
        mimeMessage

    let sendEmail (config: EmailConfiguration) (message: EmailMessage) : Task<Result<unit, string>> =
        task {
            try
                use client = new SmtpClient()

                // Connect to SMTP server
                do! client.ConnectAsync(config.SmtpServer, config.SmtpPort, SecureSocketOptions.Auto)

                // Authenticate
                do! client.AuthenticateAsync(config.SmtpUsername, config.SmtpPassword)

                let mimeMessage = toMimeMessage config message

                let sendRequest = MailKit.SendRequest(mimeMessage)
                // Send email
                let! _ = client.SendAsync(sendRequest)

                // Disconnect
                do! client.DisconnectAsync(true)

                return Ok()
            with ex ->
                return Error $"Failed to send email to {message.To |> maskEmail}: {ex.Message}"
        }

    let sendEmails
        (config: EmailConfiguration)
        (messages: EmailMessage list)
        : Task<(EmailMessage * Result<unit, string>) list> =
        task {
            use client = new SmtpClient()
            do! client.ConnectAsync(config.SmtpServer, config.SmtpPort, SecureSocketOptions.Auto)
            do! client.AuthenticateAsync(config.SmtpUsername, config.SmtpPassword)

            let results = List()

            for message in messages do
                let! result =
                    task {
                        try
                            let mimeMessage = toMimeMessage config message
                            let sendRequest = MailKit.SendRequest(mimeMessage)
                            let! _ = client.SendAsync(sendRequest)
                            return Ok()
                        with ex ->
                            return Error $"Failed to send email to {message.To |> maskEmail}: {ex.Message}"
                    }

                results.Add((message, result))

            do! client.DisconnectAsync(true)
            return results |> Seq.toList
        }

    /// Builds the SMTP configuration from raw settings (null or blank = missing).
    /// None when server, port, username, password or from-address is missing, or the port is not a number.
    /// A missing from-name falls back to the from-address.
    let configFromSettings
        (server: string)
        (port: string)
        (username: string)
        (password: string)
        (fromEmail: string)
        (fromName: string)
        : EmailConfiguration option =
        let value (s: string) =
            if System.String.IsNullOrWhiteSpace s then
                None
            else
                Some(s.Trim())

        match value server, value port, value username, value password, value fromEmail with
        | Some server, Some port, Some username, Some password, Some fromEmail ->
            match System.Int32.TryParse port with
            | true, portNumber ->
                Some {
                    SmtpServer = server
                    SmtpPort = portNumber
                    SmtpUsername = username
                    SmtpPassword = password
                    FromEmail = fromEmail
                    FromName = value fromName |> Option.defaultValue fromEmail
                }
            | false, _ -> None
        | _ -> None

    /// Tasters who can get the results email: everyone with a non-blank email address.
    /// Returns (taster, trimmed email) in the order of the input list.
    let resultsRecipients (tasters: Taster list) : (Taster * string) list =
        tasters
        |> List.choose (fun taster ->
            taster.Email
            |> Option.filter (System.String.IsNullOrWhiteSpace >> not)
            |> Option.map (fun email -> taster, email.Trim()))

    /// Tasters who can get their personal scoring link by email: they need both an email address and a token.
    /// Returns (taster, email, token) in the order of the input list.
    let scoringLinkRecipients (tasters: Taster list) : (Taster * string * string) list =
        tasters
        |> List.choose (fun taster ->
            match
                taster.Email
                |> Option.filter (System.String.IsNullOrWhiteSpace >> not),
                taster.Token
            with
            | Some email, Some token -> Some(taster, email.Trim(), token)
            | _ -> None)
