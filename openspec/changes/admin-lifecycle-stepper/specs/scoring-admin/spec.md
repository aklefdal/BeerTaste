## MODIFIED Requirements

### Requirement: Lifecycle controls
The dashboard SHALL show the event's lifecycle as an ordered sequence of the four states `Setup`, `Scoring`, `Closed` and `Presented`, each with a short description. States before the event's current state SHALL be marked as done, the current state SHALL be highlighted as the current step, and later states SHALL be marked as upcoming. The status of each step SHALL be available as text, not only as colour or symbols. The dashboard SHALL offer only the transitions allowed from the current state, shown as a forward move to the next state and a back move to the previous state: forward "Open scoring" in `Setup`, "Finish scoring" in `Scoring` and "Mark as presented" in `Closed`; back "Reopen scoring" in `Closed` and "Back to closed" in `Presented`. There SHALL be no back move in `Setup` or `Scoring` and no forward move in `Presented`. The lifecycle SHALL work without JavaScript. Finishing scoring while scores are missing SHALL require an explicit confirmation that states how many scores are missing.

#### Scenario: Lifecycle during scoring
- **WHEN** the admin opens the dashboard of an event in `Scoring`
- **THEN** `Setup` is marked as done, `Scoring` is the current step, and `Closed` and `Presented` are marked as upcoming
- **AND** the only move offered is the forward move "Finish scoring"

#### Scenario: Back and forward from Closed
- **WHEN** the admin opens the dashboard of an event in `Closed`
- **THEN** the dashboard offers the back move "Reopen scoring" and the forward move "Mark as presented"

#### Scenario: Going back moves the current step back
- **WHEN** the admin uses "Back to closed" for an event in `Presented`
- **THEN** the event's state becomes `Closed`
- **AND** the dashboard shows `Closed` as the current step and `Presented` as upcoming

#### Scenario: Finish with missing scores
- **WHEN** the admin taps "Finish scoring" and 5 scores are still missing
- **THEN** the admin is asked to confirm, and told that 5 scores are missing
- **AND** the state only changes after the admin confirms

#### Scenario: Present the results
- **WHEN** the admin taps "Mark as presented" for an event in `Closed`
- **THEN** the event's state becomes `Presented`
- **AND** the dashboard offers "Back to closed"

### Requirement: Score matrix
From the moment scoring opens (`Scoring`, `Closed` and `Presented`), the dashboard SHALL show a matrix of beers by tasters with every current score, clearly marking missing scores. It SHALL show per taster how many beers they have scored out of the total. In `Setup` the dashboard SHALL NOT show the matrix.

#### Scenario: Progress during scoring
- **WHEN** the admin opens the dashboard while Ola has scored 10 of 12 beers
- **THEN** Ola's column shows 10 / 12 and the two missing scores are marked

#### Scenario: No matrix before scoring opens
- **WHEN** the admin opens the dashboard of an event in `Setup`
- **THEN** no score matrix is shown

## ADDED Requirements

### Requirement: What to do in the current state
Next to the lifecycle, the dashboard SHALL show a "What now?" panel that explains the current state in one sentence and lists what the admin does in it, with figures from the event and links to where it is done:
- `Setup`: the number of beers (link to the Beers page) and tasters (link to the Tasters page), whether the minimum for opening scoring is met and otherwise what is missing, and a link to the signup QR code.
- `Scoring`: how many scores are given out of the total (beers × tasters) and how many tasters have scored every beer.
- `Closed`: how many scores are missing, or that all scores are in, and that the results can be checked and a test email sent before presenting.
- `Presented`: a link to the results, and whether the results email has been sent (when, and to how many) or not yet.

#### Scenario: Setup not ready
- **WHEN** the admin opens the dashboard of an event in `Setup` with 3 beers and 1 taster
- **THEN** the panel shows 3 beers and 1 taster with links to the Beers and Tasters pages
- **AND** it says that at least two tasters are needed to open scoring

#### Scenario: Scoring progress
- **WHEN** the admin opens the dashboard of an event in `Scoring` with 4 beers and 3 tasters, where 9 scores are given and one taster has scored all 4 beers
- **THEN** the panel shows that 9 of 12 scores are given and that 1 of 3 tasters has scored every beer

#### Scenario: Closed with missing scores
- **WHEN** the admin opens the dashboard of an event in `Closed` with 2 missing scores
- **THEN** the panel says that 2 scores are missing and links to the results and the test email

#### Scenario: Presented and sent
- **WHEN** the admin opens the dashboard of an event in `Presented` whose results email was sent to 4 tasters
- **THEN** the panel links to the results and shows when the results email was sent and that 4 emails were sent

#### Scenario: Localized panel
- **WHEN** the dashboard is shown in Norwegian
- **THEN** the lifecycle descriptions, step statuses and the panel texts are in Norwegian
