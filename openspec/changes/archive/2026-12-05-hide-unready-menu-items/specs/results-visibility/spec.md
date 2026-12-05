## ADDED Requirements

### Requirement: Menu shows Scores and Results only when useful
The event menu SHALL show the "Scores" link only once scoring has opened (`Scoring`, `Closed` or `Presented`), and the "Results" link only once scoring is finished (`Closed` or `Presented`). In addition, each link SHALL be shown only to viewers who may see the page it leads to: admins of the event in the states above, every other viewer only when the event is `Presented`. Opening the pages directly SHALL behave as before.

#### Scenario: Event in Setup
- **WHEN** an admin of the event opens `/{beerTasteGuid}/beers` while the event is in `Setup`
- **THEN** the menu has no "Scores" link and no "Results" link

#### Scenario: Admin during scoring
- **WHEN** an admin of the event opens the event page while the event is in `Scoring`
- **THEN** the menu has a "Scores" link and no "Results" link

#### Scenario: Admin after scoring is finished
- **WHEN** an admin of the event opens the event page while the event is in `Closed`
- **THEN** the menu has both a "Scores" and a "Results" link

#### Scenario: Taster before presentation
- **WHEN** a viewer who is not admin for the event opens the event page while the event is in `Scoring` or `Closed`
- **THEN** the menu has no "Scores" link and no "Results" link

#### Scenario: Everyone after presentation
- **WHEN** a viewer who is not logged in opens the event page of a `Presented` event
- **THEN** the menu has both a "Scores" and a "Results" link

#### Scenario: Old event without a stored state
- **WHEN** a viewer who is not logged in opens the event page of an event that has no stored scoring state
- **THEN** the menu has both a "Scores" and a "Results" link

#### Scenario: Direct URL still works for admins
- **WHEN** an admin of the event opens `/{beerTasteGuid}/scores` while the event is in `Setup`
- **THEN** the score table is shown as before, even though the menu has no "Scores" link
