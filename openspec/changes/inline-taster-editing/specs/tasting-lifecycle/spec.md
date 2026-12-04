## MODIFIED Requirements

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
