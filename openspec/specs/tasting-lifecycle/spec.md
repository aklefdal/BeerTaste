# tasting-lifecycle Specification

## Purpose

Defines the scoring state of a beer tasting event, which transitions between states are allowed, and how the state decides who may change scores and when beers and tasters may be replaced.

## Requirements

### Requirement: Event lifecycle state
Every event SHALL have exactly one scoring state: `Setup`, `Scoring`, `Closed` or `Presented`. A newly created event SHALL start in `Setup`. An existing event that has no stored scoring state SHALL be treated as `Presented`.

#### Scenario: New event starts in Setup
- **WHEN** an event is created
- **THEN** its scoring state is `Setup`

#### Scenario: Legacy event is treated as Presented
- **WHEN** an event that was created before scoring states existed is loaded
- **THEN** its scoring state is `Presented`
- **AND** its scores and results are shown as before

### Requirement: Allowed state transitions
Only an admin SHALL change the scoring state. Only `Setup` -> `Scoring`, `Scoring` -> `Closed`, `Closed` -> `Scoring` (reopen), `Closed` -> `Presented` (present) and `Presented` -> `Closed` (back to closed) are allowed. Opening scoring (`Setup` -> `Scoring`) SHALL additionally require that the event has at least two beers and at least two tasters. Any other transition, and opening scoring without enough beers or tasters, SHALL be rejected and leave the state unchanged.

#### Scenario: Admin opens scoring
- **WHEN** an admin opens scoring for an event in `Setup` that has at least two beers and two tasters
- **THEN** the event's state becomes `Scoring`

#### Scenario: Opening scoring without enough beers or tasters is rejected
- **WHEN** an admin opens scoring for an event in `Setup` that has fewer than two beers or fewer than two tasters
- **THEN** the state stays `Setup`
- **AND** the admin is told what is missing

#### Scenario: One beer is not enough
- **WHEN** an admin opens scoring for an event in `Setup` with 1 beer and 5 tasters
- **THEN** the state stays `Setup`
- **AND** the admin is told that at least two beers are needed

#### Scenario: Both missing
- **WHEN** an admin opens scoring for an event in `Setup` with 1 beer and 1 taster
- **THEN** the state stays `Setup`
- **AND** the admin is told that at least two beers and at least two tasters are needed

#### Scenario: Dashboard shows what is missing before opening
- **WHEN** an admin opens the dashboard of an event in `Setup` with 3 beers and 1 taster
- **THEN** the dashboard says that at least two tasters are needed before scoring can open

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

### Requirement: Complete score matrix when scoring opens
When scoring opens for the first time, the system SHALL make sure there is a score entry, initially empty, for every combination of beer and taster in the event, so that results always cover every beer and taster.

#### Scenario: Empty scores are created on open
- **WHEN** scoring is opened for an event with 3 beers and 4 tasters
- **THEN** the event has 12 score entries, all without a value

#### Scenario: Reopening keeps existing scores
- **WHEN** scoring is reopened for a `Closed` event
- **THEN** no existing score value is cleared or replaced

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

### Requirement: Beers and tasters are frozen after Setup
Beers and tasters SHALL only be replaced from the Excel workbook while the event is in `Setup`. Tasters SHALL only be added (by signup or by the admin) or removed (by the admin), and beers SHALL only be added or removed (by the admin on the web), while the event is in `Setup`. Once scoring has opened, any attempt to push beers or tasters, or to add or remove a beer or a taster, SHALL be refused with an explanation, and stored data SHALL be left unchanged. In `Scoring` and `Closed` the admin MAY still edit a taster's name, email address and birth year, and a beer's details (everything except its id).

#### Scenario: Console push refused during Scoring
- **WHEN** the event is in `Scoring` and the admin runs the Console workflow and confirms the beers or tasters
- **THEN** nothing is written to storage
- **AND** the Console explains that beers and tasters are locked because scoring has opened

#### Scenario: Signup refused during Scoring
- **WHEN** the event is in `Scoring` and a guest submits the signup form
- **THEN** no taster is added

#### Scenario: Admin add refused during Scoring
- **WHEN** the event is in `Scoring` and the admin tries to add a taster
- **THEN** no taster is added

#### Scenario: Admin corrects a name during Scoring
- **WHEN** the event is in `Scoring` and the admin changes a taster's name
- **THEN** the name is changed and the set of tasters is otherwise unchanged

#### Scenario: Admin corrects a beer during Closed
- **WHEN** the event is in `Closed` and the admin changes the ABV of beer 4
- **THEN** the ABV is changed, beer 4 keeps its id and scores, and the set of beers is otherwise unchanged

#### Scenario: Beer removal refused during Scoring
- **WHEN** the event is in `Scoring` and the admin tries to remove a beer
- **THEN** no beer is removed

### Requirement: Renaming a taster keeps their scores
When a taster is renamed, every score the taster has, including empty score entries, SHALL belong to the new name afterwards, and no score SHALL remain under the old name. Results SHALL show the new name.

#### Scenario: Rename during Closed
- **WHEN** the event is in `Closed`, Per has scores for 12 beers, and the admin renames Per to "Per H."
- **THEN** "Per H." has the same 12 score entries with the same values
- **AND** no score entry for "Per" remains

### Requirement: Scores are owned by the web
The Excel workbook SHALL NOT be a source of scores. The Console workflow SHALL NOT create or read a score sheet and SHALL NOT write, replace or delete scores.

#### Scenario: Console run does not touch scores
- **WHEN** the admin runs the Console workflow for an event that has scores entered on the web
- **THEN** all those scores are unchanged afterwards
