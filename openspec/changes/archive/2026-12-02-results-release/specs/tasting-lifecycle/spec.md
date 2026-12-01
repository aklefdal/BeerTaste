# Spec Delta

## REMOVED Requirements

### Requirement: Event scoring state
**Reason**: A fourth state, `Presented`, is added and events without a stored state are now treated as `Presented` instead of `Closed`. Replaced by "Event lifecycle state".
**Migration**: See "Event lifecycle state". Events without a stored scoring state are treated as `Presented`, so their results stay public.

## ADDED Requirements

### Requirement: Event lifecycle state
Every event SHALL have exactly one scoring state: `Setup`, `Scoring`, `Closed` or `Presented`. A newly created event SHALL start in `Setup`. An existing event that has no stored scoring state SHALL be treated as `Presented`.

#### Scenario: New event starts in Setup
- **WHEN** an event is created
- **THEN** its scoring state is `Setup`

#### Scenario: Legacy event is treated as Presented
- **WHEN** an event that was created before scoring states existed is loaded
- **THEN** its scoring state is `Presented`
- **AND** its scores and results are shown as before

## MODIFIED Requirements

### Requirement: Allowed state transitions
Only an admin SHALL change the scoring state. Only `Setup` -> `Scoring`, `Scoring` -> `Closed`, `Closed` -> `Scoring` (reopen), `Closed` -> `Presented` (present) and `Presented` -> `Closed` (back to closed) are allowed. Any other transition SHALL be rejected and leave the state unchanged.

#### Scenario: Admin opens scoring
- **WHEN** an admin opens scoring for an event in `Setup` that has at least one beer and one taster
- **THEN** the event's state becomes `Scoring`

#### Scenario: Opening scoring without beers or tasters is rejected
- **WHEN** an admin opens scoring for an event in `Setup` that has no beers or no tasters
- **THEN** the state stays `Setup`
- **AND** the admin is told what is missing

#### Scenario: Admin finishes scoring
- **WHEN** an admin finishes scoring for an event in `Scoring`
- **THEN** the event's state becomes `Closed`

#### Scenario: Admin reopens scoring
- **WHEN** an admin reopens scoring for an event in `Closed`
- **THEN** the event's state becomes `Scoring`
- **AND** all scores entered so far are kept

#### Scenario: Admin presents the results
- **WHEN** an admin marks an event in `Closed` as presented
- **THEN** the event's state becomes `Presented`

#### Scenario: Admin takes the event back to Closed
- **WHEN** an admin takes an event in `Presented` back to closed
- **THEN** the event's state becomes `Closed`
- **AND** all scores are kept

#### Scenario: Invalid transition is rejected
- **WHEN** a transition from `Scoring` to `Setup`, from `Closed` to `Setup`, from `Scoring` to `Presented` or from `Presented` to `Scoring` is requested
- **THEN** the request is rejected and the state is unchanged

### Requirement: Taster score writes depend on state
A taster SHALL be able to change their own scores only while the event is in `Scoring`. In `Setup`, `Closed` and `Presented`, a taster's attempt to change a score SHALL be rejected and the stored score left unchanged.

#### Scenario: Taster scores during Scoring
- **WHEN** the event is in `Scoring` and a taster submits a score
- **THEN** the score is saved

#### Scenario: Taster score after Closed is rejected
- **WHEN** the event is in `Closed` and a taster submits a score
- **THEN** the score is not changed
- **AND** the taster is told that scoring is finished

#### Scenario: Taster score after Presented is rejected
- **WHEN** the event is in `Presented` and a taster submits a score
- **THEN** the score is not changed
- **AND** the taster is told that scoring is finished

### Requirement: Admin score writes depend on state
An admin SHALL be able to change any taster's score while the event is in `Scoring` or `Closed`. Admin score changes SHALL be rejected in `Setup` and `Presented`.

#### Scenario: Admin corrects a score after Closed
- **WHEN** the event is in `Closed` and an admin changes a taster's score
- **THEN** the score is saved

#### Scenario: Admin score change after Presented is rejected
- **WHEN** the event is in `Presented` and an admin changes a taster's score
- **THEN** the score is not changed
- **AND** the admin is told to take the event back to `Closed` first
