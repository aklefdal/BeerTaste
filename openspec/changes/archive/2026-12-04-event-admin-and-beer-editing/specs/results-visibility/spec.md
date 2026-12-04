# Spec Delta

## MODIFIED Requirements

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
