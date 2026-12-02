# Spec Delta

## MODIFIED Requirements

### Requirement: Beers and tasters are frozen after Setup
Beers and tasters SHALL only be replaced from the Excel workbook while the event is in `Setup`, and tasters SHALL only be added (by signup) or removed (by the admin) while the event is in `Setup`. Once scoring has opened, any attempt to push beers or tasters, add a taster or remove a taster SHALL be refused with an explanation and stored data SHALL be left unchanged. The admin MAY still edit a taster's name, email address and birth year in `Scoring` and `Closed`.

#### Scenario: Console push refused during Scoring
- **WHEN** the event is in `Scoring` and the admin runs the Console workflow and confirms the beers or tasters
- **THEN** nothing is written to storage
- **AND** the Console explains that beers and tasters are locked because scoring has opened

#### Scenario: Signup refused during Scoring
- **WHEN** the event is in `Scoring` and a guest submits the signup form
- **THEN** no taster is added

#### Scenario: Admin corrects a name during Scoring
- **WHEN** the event is in `Scoring` and the admin changes a taster's name
- **THEN** the name is changed and the set of tasters is otherwise unchanged

## ADDED Requirements

### Requirement: Renaming a taster keeps their scores
When a taster is renamed, every score the taster has, including empty score entries, SHALL belong to the new name afterwards, and no score SHALL remain under the old name. Results SHALL show the new name.

#### Scenario: Rename during Closed
- **WHEN** the event is in `Closed`, Per has scores for 12 beers, and the admin renames Per to "Per H."
- **THEN** "Per H." has the same 12 score entries with the same values
- **AND** no score entry for "Per" remains
