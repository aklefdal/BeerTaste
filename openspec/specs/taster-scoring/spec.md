# taster-scoring Specification

## Purpose

Lets each taster score the beers of an event from their own phone through a personal secret link, without logging in, in a way that stays usable for tasters with impaired dexterity and vision.

## Requirements

### Requirement: Personal secret scoring token
Every taster in an event SHALL have a scoring token with at least 122 bits of randomness, unique across all events. The token alone SHALL identify both the event and the taster. It SHALL NOT be derived from the event GUID, short name or taster name.

#### Scenario: Tasters get distinct tokens
- **WHEN** tasters are added to an event
- **THEN** each taster has a token that differs from every other taster's token in any event

### Requirement: Tokens survive taster updates
When tasters are pushed again during `Setup`, a taster whose name is unchanged SHALL keep their existing token. A new taster SHALL get a new token. A removed taster's token SHALL stop working.

#### Scenario: Existing taster keeps token
- **WHEN** the Tasters sheet is pushed again with Ola still present and Kari added
- **THEN** Ola's scoring link still works
- **AND** Kari has a new working scoring link

#### Scenario: Removed taster loses access
- **WHEN** the Tasters sheet is pushed again without Per
- **THEN** opening Per's old scoring link shows a "link not valid" page

### Requirement: Tokens survive admin edits
When the admin changes a taster's name, email address or birth year, the taster SHALL keep their scoring token, and their scoring page SHALL greet them by the new name and show the scores they have entered.

#### Scenario: Renamed taster keeps their link
- **WHEN** the admin renames "Beerlover69" to "Per H." after they have scored 3 beers
- **THEN** their existing scoring link still works
- **AND** the page greets them as "Per H." and shows their 3 scores

### Requirement: Scoring link
The scoring page SHALL be reachable at `/score/{token}` without a login. An unknown or malformed token SHALL give a "link not valid" page with HTTP status 404 and SHALL NOT reveal whether any event or taster exists.

#### Scenario: Valid link opens scoring page
- **WHEN** a taster opens `/score/{token}` with their token
- **THEN** the page greets the taster by name and shows the event's beers

#### Scenario: Invalid link
- **WHEN** someone opens `/score/{token}` with a token that does not exist
- **THEN** a "link not valid" page is shown with status 404

### Requirement: Token is not leaked
The scoring page SHALL NOT send its URL as referrer to other sites, SHALL NOT be indexed by search engines, and SHALL NOT show or link to any other taster's scores or scoring link.

#### Scenario: No referrer or indexing
- **WHEN** the scoring page is served
- **THEN** it sets a `no-referrer` referrer policy and a `noindex` directive

### Requirement: One beer at a time
The scoring page SHALL show one beer at a time with its number (large) and name, the taster's current score for it, a position indicator (for example "4 / 12") and previous/next controls. Beers SHALL be ordered by beer number.

#### Scenario: Navigating beers
- **WHEN** the taster is on beer 4 of 12 and taps "Next"
- **THEN** beer 5 is shown with its current score, if any

### Requirement: Score entry by tapping
The taster SHALL score a beer by tapping one of ten buttons labelled 1 to 10. A tap SHALL save the score immediately, and the page SHALL then show a clear confirmation of the saved value. Tapping another button SHALL replace the score.

#### Scenario: Score is saved on tap
- **WHEN** the taster taps 6 on beer 4
- **THEN** the score 6 for beer 4 is stored
- **AND** the page marks 6 as selected and shows that it is saved

#### Scenario: Changing a score
- **WHEN** the taster has scored 6 on beer 4 and then taps 7
- **THEN** the stored score for beer 4 becomes 7

#### Scenario: Out-of-range value is rejected
- **WHEN** a request tries to save a score outside 1 to 10, or for a beer not in the event
- **THEN** nothing is stored and the request is rejected

### Requirement: Progress overview
The scoring page SHALL show an overview of all beers, marking which ones the taster has scored, and allow jumping directly to any beer. It SHALL show how many beers are scored out of the total.

#### Scenario: Jump to unscored beer
- **WHEN** the taster has scored beers 1-3 and opens the overview
- **THEN** beers 1-3 are marked as scored, the rest as not scored
- **AND** tapping beer 9 shows beer 9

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

### Requirement: Registration confirmation on the scoring page
Right after a signup, the scoring page SHALL say that the taster is registered and, unless the confirmation email failed or was not sent, that the link has also been sent by email. If no email was sent, it SHALL say so and suggest bookmarking the page. The confirmation SHALL NOT show the taster's email address.

#### Scenario: Just registered
- **WHEN** Kari is redirected to their scoring page after signing up and the email was sent
- **THEN** the page says Kari is registered and that the link was sent by email
- **AND** it says that scoring has not started yet

#### Scenario: Opening the link later
- **WHEN** Kari opens their scoring link from the email later
- **THEN** the page shows no registration confirmation

### Requirement: Mobile-first layout
The scoring page SHALL be designed for phone screens from 320 CSS px wide in portrait, with no horizontal scrolling and no need to zoom. Zoom SHALL NOT be disabled. All score and navigation controls SHALL be at least 56 x 56 CSS px with at least 8 CSS px spacing between them.

#### Scenario: Small phone
- **WHEN** the scoring page is shown on a 320 px wide screen
- **THEN** all ten score buttons and the navigation are visible without horizontal scrolling and meet the minimum size

### Requirement: Accessible for impaired dexterity and vision
The scoring page SHALL meet WCAG 2.2 AA. It SHALL use body text at least 18 CSS px, contrast at least 7:1 for text and controls, selection not shown by colour alone, no gestures that require precision (no sliders, drag, swipe, double-tap or long-press), and native buttons that expose their pressed state and labels to assistive technology.

#### Scenario: Selected score without colour
- **WHEN** a score is selected and the page is viewed in greyscale
- **THEN** the selected button is still distinguishable (for example by an inverted style and a check mark)

#### Scenario: Screen reader announces score
- **WHEN** a screen reader user focuses the 6 button on beer 4 after scoring it
- **THEN** it is announced as a pressed button with a label that includes the score and beer

### Requirement: Works without JavaScript
Scoring SHALL work with plain HTML form posts when JavaScript is unavailable. With JavaScript available, the page SHALL save scores without a full page reload and show the same confirmation.

#### Scenario: Scoring without JavaScript
- **WHEN** JavaScript is disabled and the taster taps 8
- **THEN** the score is saved and the page reloads showing 8 as selected and saved

### Requirement: Localized scoring page
All text on the scoring page SHALL be available in English and Norwegian, chosen in the same way as the rest of the site.

#### Scenario: Norwegian taster
- **WHEN** a taster whose browser prefers Norwegian opens the scoring page
- **THEN** all labels and messages are in Norwegian
