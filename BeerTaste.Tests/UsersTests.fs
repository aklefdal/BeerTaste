module BeerTaste.Tests.UsersTests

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

module IsAdminTests =
    let admins = [
        "Admin@Example.com"
        "other@example.com"
    ]

    [<Fact>]
    let ``user with email in list is admin`` () =
        Assert.True(Users.isAdmin admins (makeUser (Some "other@example.com")))

    [<Fact>]
    let ``email comparison is case-insensitive`` () =
        Assert.True(Users.isAdmin admins (makeUser (Some "admin@EXAMPLE.com")))

    [<Fact>]
    let ``user with email not in list is not admin`` () =
        Assert.False(Users.isAdmin admins (makeUser (Some "someone@example.com")))

    [<Fact>]
    let ``user without email is not admin`` () =
        Assert.False(Users.isAdmin admins (makeUser None))

    [<Fact>]
    let ``nobody is admin when the list is empty`` () =
        Assert.False(Users.isAdmin [] (makeUser (Some "admin@example.com")))

module EntityTests =
    [<Fact>]
    let ``user with email survives entity round-trip`` () =
        let user = makeUser (Some "admin@example.com")
        Assert.Equal(user, user |> Users.userToEntity |> Users.entityToUser)

    [<Fact>]
    let ``user without email survives entity round-trip`` () =
        let user = makeUser None
        Assert.Equal(user, user |> Users.userToEntity |> Users.entityToUser)
