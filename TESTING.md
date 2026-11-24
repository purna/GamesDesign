# Games Design — Testing guide

## Current approach
No automated tests or build. Open affected HTML in a browser; test changed flows on desktop and mobile/touch.

## Minimum acceptance checks
- Review the diff and affected entry points.
- Check errors and regressions in changed flows.
- Check desktop and touch/mobile interactions where relevant.
- Validate persistence, data migration and offline behaviour if affected.
- Record exact manual checks, pass/fail results and untested scenarios in the PR or commit summary.

## Future automation
Add targeted tests/CI only as project structure permits; do not replace existing deployment workflows.