namespace BeerTaste.Common

open System

/// Why a user is admin for an event.
type AdminRole =
    /// The verified email is in BeerTaste:AdminEmails: admin for every event.
    | GlobalAdmin
    /// The verified email equals the event's assigned admin email: admin for that event only.
    | EventAdmin

module EventAdmins =
    /// The user's admin role for an event with the given assigned admin email. A global admin wins over an
    /// event admin. Emails are compared trimmed and case-insensitively; a user without a verified email
    /// (Email = None) never has a role.
    let roleFor (globalAdmins: string list) (eventAdminEmail: string option) (user: User) : AdminRole option =
        if Users.isAdmin globalAdmins user then
            Some GlobalAdmin
        else
            match user.Email, eventAdminEmail with
            | Some email, Some assigned when
                assigned.Trim() <> ""
                && String.Equals(email.Trim(), assigned.Trim(), StringComparison.OrdinalIgnoreCase)
                ->
                Some EventAdmin
            | _ -> None

    /// Whether the event is in the user's "Your events" list on the homepage: the user is its assigned event
    /// admin (verified email equal to the admin email, trimmed and case-insensitive), or the user is a global admin
    /// and the event has no assigned admin. Events assigned to someone else are not listed for a global admin.
    let isListed (globalAdmins: string list) (eventAdminEmail: string option) (user: User) : bool =
        let assigned =
            eventAdminEmail
            |> Option.map _.Trim()
            |> Option.filter (fun email -> email <> "")

        match user.Email, assigned with
        | None, _ -> false
        | Some email, Some assigned -> String.Equals(email.Trim(), assigned, StringComparison.OrdinalIgnoreCase)
        | Some _, None -> Users.isAdmin globalAdmins user

    /// Only a global admin may set, change or clear an event's admin email.
    let canAssignAdmin (role: AdminRole option) : bool = role = Some GlobalAdmin
