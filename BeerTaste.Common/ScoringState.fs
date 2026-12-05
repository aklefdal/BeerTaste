namespace BeerTaste.Common

/// The scoring state of a beer tasting event: Setup -> Scoring -> Closed -> Presented
/// (and Closed -> Scoring on reopen, Presented -> Closed when taken back).
type ScoringState =
    | Setup
    | Scoring
    | Closed
    | Presented

/// An admin command that changes the scoring state of an event.
type StateCommand =
    | Open
    | Finish
    | Reopen
    | Present
    | Unpresent

/// Why a requested state transition was rejected.
type TransitionError = InvalidTransition of from: ScoringState * command: StateCommand

/// Who is trying to write a score.
[<RequireQualifiedAccess>]
type Actor =
    | Taster
    | Admin

module ScoringState =
    let toString (state: ScoringState) : string =
        match state with
        | Setup -> "Setup"
        | Scoring -> "Scoring"
        | Closed -> "Closed"
        | Presented -> "Presented"

    let tryParse (value: string) : ScoringState option =
        match value with
        | "Setup" -> Some Setup
        | "Scoring" -> Some Scoring
        | "Closed" -> Some Closed
        | "Presented" -> Some Presented
        | _ -> None

    /// Applies a command to a state. Only Setup -> Scoring (Open), Scoring -> Closed (Finish),
    /// Closed -> Scoring (Reopen), Closed -> Presented (Present) and Presented -> Closed (Unpresent) are allowed.
    let transition (state: ScoringState) (command: StateCommand) : Result<ScoringState, TransitionError> =
        match state, command with
        | Setup, Open -> Ok Scoring
        | Scoring, Finish -> Ok Closed
        | Closed, Reopen -> Ok Scoring
        | Closed, Present -> Ok Presented
        | Presented, Unpresent -> Ok Closed
        | _ -> Error(InvalidTransition(state, command))

    /// The states in lifecycle order, as shown by the admin dashboard's stepper.
    let all: ScoringState list = [ Setup; Scoring; Closed; Presented ]

    /// The command that moves an event one step forward in the lifecycle, if any.
    let forward (state: ScoringState) : StateCommand option =
        match state with
        | Setup -> Some Open
        | Scoring -> Some Finish
        | Closed -> Some Present
        | Presented -> None

    /// The command that moves an event one step back in the lifecycle, if any.
    let backward (state: ScoringState) : StateCommand option =
        match state with
        | Closed -> Some Reopen
        | Presented -> Some Unpresent
        | Setup
        | Scoring -> None

module ScoreWrites =
    /// Tasters may only write while scoring is open. Admins may write while scoring is open or closed.
    /// Nobody may write in Setup or Presented.
    let canWrite (actor: Actor) (state: ScoringState) : bool =
        match actor, state with
        | Actor.Taster, Scoring -> true
        | Actor.Admin, (Scoring | Closed) -> true
        | _ -> false

module TasterEdits =
    /// The admin may edit a taster's name, email and birth year until the results are presented.
    let canEdit (state: ScoringState) : bool =
        match state with
        | Setup
        | Scoring
        | Closed -> true
        | Presented -> false

    /// Tasters are only added (signup) or removed (admin) before scoring opens.
    let canAddOrRemove (state: ScoringState) : bool = state = Setup

module BeerEdits =
    /// The admin may edit a beer's details (everything except its id) until the results are presented.
    let canEdit (state: ScoringState) : bool =
        match state with
        | Setup
        | Scoring
        | Closed -> true
        | Presented -> false

    /// Beers are only added or removed before scoring opens.
    let canAddOrRemove (state: ScoringState) : bool = state = Setup

/// What an event in Setup still lacks before scoring can open.
type OpenRequirement =
    | NeedsTwoBeers
    | NeedsTwoTasters

module OpenScoring =
    [<Literal>]
    let MinBeers = 2

    [<Literal>]
    let MinTasters = 2

    /// The requirements for opening scoring that are not met yet; empty when scoring can open.
    let missingRequirements (beerCount: int) (tasterCount: int) : OpenRequirement list = [
        if beerCount < MinBeers then
            NeedsTwoBeers
        if tasterCount < MinTasters then
            NeedsTwoTasters
    ]

module ResultsVisibility =
    /// Results and the score table are shown to admins in every state, and to everyone once presented.
    let canSee (isAdmin: bool) (state: ScoringState) : bool = isAdmin || state = Presented

module MenuLinks =
    /// The event menu shows Scores once scoring has opened, and only to viewers who may see the score table.
    let showScores (isAdmin: bool) (state: ScoringState) : bool =
        state <> Setup
        && ResultsVisibility.canSee isAdmin state

    /// The event menu shows Results once scoring is finished, and only to viewers who may see the results.
    let showResults (isAdmin: bool) (state: ScoringState) : bool =
        (state = Closed || state = Presented)
        && ResultsVisibility.canSee isAdmin state
