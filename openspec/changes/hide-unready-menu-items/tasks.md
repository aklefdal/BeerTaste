## 1. Common

- [ ] 1.1 In `ScoringState.fs` add `module MenuLinks` with pure `showScores (isAdmin: bool) (state: ScoringState)` (state not `Setup` and `ResultsVisibility.canSee`) and `showResults` (state `Closed`/`Presented` and `ResultsVisibility.canSee`)
- [ ] 1.2 Tests in `ScoringStateTests.fs`: every state × admin/not admin for both functions

## 2. Web

- [ ] 2.1 Add `ScoringState: ScoringState option` to `Layout.PageContext`; fill it in `pageContext` from the event (`None` without an event); fix every other place that builds a `PageContext`
- [ ] 2.2 `Layout.topNavigation`: show the Scores link only when `MenuLinks.showScores (isAdmin page) state`, the Results link only when `MenuLinks.showResults (isAdmin page) state`; hide both when the state is `None`

## 3. Docs and verification

- [ ] 3.1 Update `CLAUDE.md` and `.github/copilot-instructions.md` (menu rule, `PageContext.ScoringState`, `MenuLinks`)
- [ ] 3.2 Run `.\Format.ps1`, `dotnet build` and `dotnet test`
- [ ] 3.3 Check manually: menu in `Setup` (no Scores/Results), `Scoring` (admin: Scores), `Closed` (admin: both; visitor: none), `Presented` (everyone: both); direct `/{guid}/scores` still works for an admin in `Setup`
