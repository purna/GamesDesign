# Games Design — AI instructions

## Context loading (minimise tokens)
Read this file first. Inspect only files relevant to the request. Open `ARCHITECTURE.md` for cross-module work, `FEATURES.md` for roadmap/status questions, and `TESTING.md` for unfamiliar checks. Do not load every document by default or repeatedly summarise the entire repository.

## Implement
- Reuse existing HTML/JS tools, shared research-library modules, and data files; avoid duplicate systems.
- Preserve UAL unit mappings (Units 1–3), assessment contracts, saved student work formats, offline behaviour and touch controls.
- Prefer focused patches; avoid unrelated rewrites and new dependencies.
- For substantial changes, state acceptance criteria and affected modules briefly before editing.

## Verify and report
- No npm/vitest available; verify by opening affected HTML in a browser and checking changed flows on desktop and mobile.
- Update `FEATURES.md` only when status changes, `ARCHITECTURE.md` only when interfaces change, and `CHANGELOG.md` only for meaningful user-facing changes.
- Summarise changed files, checks/results, remaining issues and commit SHA concisely.
- Use focused commits; use branches for risky changes. Do not force push.