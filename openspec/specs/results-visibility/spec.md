# results-visibility Specification

## Purpose

Keeps an event's results and score table hidden from everyone except admins until the admin has presented them, so tasters cannot spoil the reveal.

## Requirements

### Requirement: Results hidden until presented
Until an event is `Presented`, a viewer who is not an admin SHALL NOT see the event's results hub, any results page or the score table. Instead they SHALL get a "results not yet available" page with HTTP status 403 that contains no scores, averages or rankings.

#### Scenario: Taster opens results during scoring
- **WHEN** a viewer who is not an admin opens `/{beerTasteGuid}/results/bestbeers` while the event is in `Scoring`
- **THEN** a "results not yet available" page is shown with status 403
- **AND** no score or result data for the event is in the response

#### Scenario: Score table before presentation
- **WHEN** a viewer who is not logged in opens `/{beerTasteGuid}/scores` while the event is in `Closed`
- **THEN** a "results not yet available" page is shown with status 403

### Requirement: Results visible to everyone after presentation
When an event is `Presented`, its results hub, every results page and the score table SHALL be shown to every viewer, logged in or not.

#### Scenario: Taster opens results after presentation
- **WHEN** a viewer who is not logged in opens `/{beerTasteGuid}/results` for a `Presented` event
- **THEN** the results hub is shown

#### Scenario: Back to closed hides results again
- **WHEN** the admin takes a `Presented` event back to `Closed`
- **THEN** viewers who are not admins get the "results not yet available" page again

### Requirement: Admins always see results
An admin for the event, either a configured admin or the event's assigned admin, SHALL see the results hub, every results page and the score table of that event in any state, so they can prepare and present the results.

#### Scenario: Admin prepares the presentation
- **WHEN** an admin opens `/{beerTasteGuid}/results/controversial` while the event is in `Closed`
- **THEN** the results page is shown with the current scores

#### Scenario: Event admin prepares the presentation
- **WHEN** the event's assigned admin opens `/{beerTasteGuid}/results/bestbeers` while the event is in `Closed`
- **THEN** the results page is shown with the current scores

#### Scenario: Event admin of another event
- **WHEN** the assigned admin of another event, who is not a configured admin, opens `/{beerTasteGuid}/results` while this event is in `Closed`
- **THEN** a "results not yet available" page is shown with status 403

### Requirement: Legacy events keep public results
Events created before scoring states existed SHALL keep showing their results and score table to every viewer.

#### Scenario: Old event
- **WHEN** a viewer who is not logged in opens the results of an event that has no stored scoring state
- **THEN** the results are shown as before

### Requirement: Beers and tasters stay public
The event page, the beers page and the tasters page SHALL stay visible to every viewer in every state.

#### Scenario: Beer list before presentation
- **WHEN** a viewer who is not logged in opens `/{beerTasteGuid}/beers` while the event is in `Scoring`
- **THEN** the beer list is shown

### Requirement: Localized not-available page
The "results not yet available" page SHALL be available in English and Norwegian, chosen in the same way as the rest of the site.

#### Scenario: Norwegian viewer
- **WHEN** a viewer whose language is Norwegian gets the "results not yet available" page
- **THEN** its text is in Norwegian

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
