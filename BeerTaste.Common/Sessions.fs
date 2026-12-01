namespace BeerTaste.Common

open System
open System.Threading.Tasks
open Azure.Data.Tables

type Session = {
    SessionId: Guid
    UserId: Guid
    AccountId: string
    AuthScheme: string
    Name: string
    /// Verified email of the user at login. None for unverified emails and sessions created before this field.
    Email: string option
    LastActiveAt: DateTimeOffset
}

/// Result of authenticating a session cookie. LastActiveUpdated tells the caller that the
/// throttled LastActiveAt write happened, so the session cookie can be refreshed at the same rate.
type AuthenticatedSession = { User: User; LastActiveUpdated: bool }

module Sessions =
    [<Literal>]
    let SessionExpiryDays = 90.0

    [<Literal>]
    let LastActiveThresholdHours = 1.0

    let isExpired (now: DateTimeOffset) (session: Session) =
        session.LastActiveAt < now.AddDays(-SessionExpiryDays)

    let shouldUpdateLastActive (now: DateTimeOffset) (session: Session) =
        session.LastActiveAt < now.AddHours(-LastActiveThresholdHours)

    let sessionToEntity (session: Session) : TableEntity =
        let entity = TableEntity(session.SessionId.ToString(), session.SessionId.ToString())
        entity.Add("UserId", session.UserId.ToString()) // Guid as string
        entity.Add("AccountId", session.AccountId)
        entity.Add("AuthScheme", session.AuthScheme)
        entity.Add("Name", session.Name)
        entity.Add("Email", session.Email |> Option.toObj)
        entity.Add("LastActiveAt", session.LastActiveAt.ToString("o")) // ISO 8601 format
        entity

    let entityToSession (entity: TableEntity) : Session = {
        SessionId = entity.RowKey |> Guid.Parse
        UserId = entity.GetString("UserId") |> Guid.Parse
        AccountId = entity.GetString("AccountId")
        AuthScheme = entity.GetString("AuthScheme")
        Name = entity.GetString("Name")
        Email = entity.GetString("Email") |> Option.ofObj
        LastActiveAt =
            DateTimeOffset.ParseExact(
                entity.GetString("LastActiveAt"),
                "o",
                System.Globalization.CultureInfo.InvariantCulture
            )
    }

    let addSession (sessionsTable: TableClient) (session: Session) : Task =
        task {
            let entity = sessionToEntity session
            let! _ = sessionsTable.UpsertEntityAsync(entity)
            ()
        }

    let fetchSession (sessionsTable: TableClient) (sessionId: Guid) : Task<Session option> =
        task {
            try
                let! response = sessionsTable.GetEntityAsync<TableEntity>(sessionId.ToString(), sessionId.ToString())

                return response.Value |> entityToSession |> Some
            with :? Azure.RequestFailedException as ex when ex.Status = 404 ->
                return None
        }

    let deleteSession (sessionsTable: TableClient) (sessionId: Guid) : Task =
        task {
            try
                let! _ = sessionsTable.DeleteEntityAsync(sessionId.ToString(), sessionId.ToString())

                ()
            with :? Azure.RequestFailedException as ex when ex.Status = 404 ->
                ()
        }

    let authenticateSession (sessionsTable: TableClient) (sessionId: Guid) : Task<AuthenticatedSession option> =
        task {
            match! fetchSession sessionsTable sessionId with
            | None -> return None
            | Some session ->
                let now = DateTimeOffset.UtcNow

                if isExpired now session then
                    do! deleteSession sessionsTable sessionId
                    return None
                else
                    let updateLastActive = shouldUpdateLastActive now session

                    if updateLastActive then
                        do! addSession sessionsTable { session with LastActiveAt = now }

                    return
                        Some {
                            User = {
                                UserId = session.UserId
                                AccountId = session.AccountId
                                AuthenticationScheme = session.AuthScheme
                                Name = session.Name
                                Email = session.Email
                            }
                            LastActiveUpdated = updateLastActive
                        }
        }
