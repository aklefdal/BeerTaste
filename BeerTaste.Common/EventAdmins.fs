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

    /// Only a global admin may set, change or clear an event's admin email.
    let canAssignAdmin (role: AdminRole option) : bool = role = Some GlobalAdmin
