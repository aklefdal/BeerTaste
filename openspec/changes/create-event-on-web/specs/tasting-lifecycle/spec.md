## MODIFIED Requirements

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
