module BeerTaste.Tests.EventAdminsTests

open System
open Xunit
open BeerTaste.Common

let makeUser email = {
    AuthenticationScheme = "Firebase"
    AccountId = "uid-1"
    UserId = Guid.NewGuid()
    Name = "Test"
    Email = email
}

let globalAdmins = [ "admin@example.com" ]

module RoleForTests =
    [<Fact>]
    let ``global admin wins over event admin`` () =
        let user = makeUser (Some "admin@example.com")
        Assert.Equal(Some GlobalAdmin, EventAdmins.roleFor globalAdmins (Some "admin@example.com") user)

    [<Fact>]
    let ``global admin has a role on an event with another admin`` () =
        let user = makeUser (Some "admin@example.com")
        Assert.Equal(Some GlobalAdmin, EventAdmins.roleFor globalAdmins (Some "kari@example.com") user)

    [<Fact>]
    let ``event email matches across case and whitespace`` () =
        let user = makeUser (Some "Kari@Example.com ")
        Assert.Equal(Some EventAdmin, EventAdmins.roleFor globalAdmins (Some "  kari@example.COM") user)

    [<Fact>]
    let ``unverified user gets no role`` () =
        let user = makeUser None
        Assert.Equal(None, EventAdmins.roleFor globalAdmins (Some "kari@example.com") user)

    [<Fact>]
    let ``empty assignment gives no role`` () =
        let user = makeUser (Some "kari@example.com")
        Assert.Equal(None, EventAdmins.roleFor globalAdmins None user)
        Assert.Equal(None, EventAdmins.roleFor globalAdmins (Some "") user)
        Assert.Equal(None, EventAdmins.roleFor globalAdmins (Some "  ") user)

    [<Fact>]
    let ``admin of another event gets no role`` () =
        let kari = makeUser (Some "kari@example.com")
        Assert.Equal(None, EventAdmins.roleFor globalAdmins (Some "per@example.com") kari)

module CanAssignAdminTests =
    [<Fact>]
    let ``only a global admin can assign`` () =
        Assert.True(EventAdmins.canAssignAdmin (Some GlobalAdmin))
        Assert.False(EventAdmins.canAssignAdmin (Some EventAdmin))
        Assert.False(EventAdmins.canAssignAdmin None)

module IsListedTests =
    [<Fact>]
    let ``own event is listed, across case and whitespace`` () =
        let user = makeUser (Some "Kari@Example.com ")
        Assert.True(EventAdmins.isListed globalAdmins (Some " kari@example.COM") user)

    [<Fact>]
    let ``global admin's own event is listed`` () =
        let user = makeUser (Some "admin@example.com")
        Assert.True(EventAdmins.isListed globalAdmins (Some "admin@example.com") user)

    [<Theory>]
    [<InlineData(null)>]
    [<InlineData("")>]
    [<InlineData("  ")>]
    let ``event without admin is listed for a global admin`` (adminEmail: string) =
        let user = makeUser (Some "admin@example.com")
        Assert.True(EventAdmins.isListed globalAdmins (Option.ofObj adminEmail) user)

    [<Fact>]
    let ``event without admin is not listed for a normal user`` () =
        let user = makeUser (Some "kari@example.com")
        Assert.False(EventAdmins.isListed globalAdmins None user)

    [<Fact>]
    let ``another admin's event is not listed for a global admin`` () =
        let user = makeUser (Some "admin@example.com")
        Assert.False(EventAdmins.isListed globalAdmins (Some "kari@example.com") user)

    [<Fact>]
    let ``another admin's event is not listed for a normal user`` () =
        let user = makeUser (Some "per@example.com")
        Assert.False(EventAdmins.isListed globalAdmins (Some "kari@example.com") user)

    [<Fact>]
    let ``user without verified email sees nothing`` () =
        let user = makeUser None
        Assert.False(EventAdmins.isListed globalAdmins None user)
        Assert.False(EventAdmins.isListed globalAdmins (Some "kari@example.com") user)
