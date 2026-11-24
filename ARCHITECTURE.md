# Games Design — Architecture

## Verified baseline
Static site: HTML/CSS/JS, no build step. Hosted on GitHub Pages. No package.json or test runner.

## Primary concerns
Interactive lesson tools (creative process, research activities, coding/narrative tools, WEX careers game), shared research library, saved student work, mobile touch input. Preserve saved work formats and UAL assessment mappings.

## Architecture map (maintain as code is inspected)
| Subsystem | Entry points / files | Dependencies | Data contracts | Tests |
| --- | --- | --- | --- | --- |
| Research library | research-learning-tools/index.html, activities/, shared/, data/ | shared nav/a11y/save/export | lesson JSON in data/ | manual browser |
| WEX careers game | WEX/index.html, js/, data/ | roles/cards JSON | student save | manual browser |
| Creative process apps | unit-1/*.html | standalone | local storage | manual browser |
| Coding/narrative tools | coding-learning-tools/*.html | standalone | local storage | manual browser |

## Change policy
Inspect relevant files before editing; reuse existing services, keep changes scoped, document cross-module interfaces and migration impacts. Do not present unverified architecture as fact.