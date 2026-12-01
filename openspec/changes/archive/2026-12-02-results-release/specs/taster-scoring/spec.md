# Spec Delta

## MODIFIED Requirements

### Requirement: State-aware scoring page
The scoring page SHALL reflect the event's scoring state. In `Setup` it SHALL say that scoring has not started yet. In `Closed` it SHALL show the taster's own scores read-only and say that scoring is finished. In `Presented` it SHALL show the same as in `Closed` plus a link to the event's results.

#### Scenario: Before scoring opens
- **WHEN** a taster opens their link while the event is in `Setup`
- **THEN** the page says scoring has not started and offers no score buttons

#### Scenario: After scoring is finished
- **WHEN** a taster opens their link while the event is in `Closed`
- **THEN** the page shows their own scores without score buttons and says scoring is finished

#### Scenario: After the results are presented
- **WHEN** a taster opens their link while the event is in `Presented`
- **THEN** the page shows their own scores without score buttons
- **AND** it links to the event's results
