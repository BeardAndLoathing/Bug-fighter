# Bug Fighter

A portrait-mode bug fighting game. `web/index.html` is the playable browser game: one file with HTML, CSS and JS together. `Assets/BugFighter/` holds the Unity C# prototype that the browser game was ported from (see `README.md`).

## Workflow
- This private GitHub repo (`BeardAndLoathing/Bug-fighter`, branch `main`) is the source of truth. The owner works from several PCs, so never rely on files that exist only on one machine.
- Start every session with `git pull`. After each finished step, commit and push to `main`.
- Never change the repo's visibility. It stays private.
- The phone build is a private claude.ai artifact: https://claude.ai/artifact/53LnS5DDUxWE7JXhk8RjAm. After pushing a change to `web/index.html`, republish it to that URL. Leave out `capabilities` when republishing so the stored `{db: {}, user: {}}` declaration (needed for cloud save) carries over. Don't use GitHub Pages; it would need the repo to be public.

## Testing
- After changing `web/index.html`, run `node tests/run.mjs`. It needs Node 22+ and Edge or Chrome, with no npm install. It runs every `tests/*.test.js` in a headless browser, each with a fresh save. Set `BF_BROWSER` if the browser isn't found.
- New game logic gets a `tests/<name>.test.js`: a JS expression that runs inside the page and resolves to `{ ok: true }`, or throws. Copy the pattern from `tests/training.test.js`.
- `web/index.html#demo` runs endless CPU vs CPU matches as a smoke test.
- `window.BF` exposes the game's state (`fight`, `save`, `Meta`, `ROSTER`, `mode()`, `arcade()` and others). For scripted checks, call `fight.step()` to fast-forward the 60 Hz simulation without waiting for real time.
- Saves live in `localStorage` under the key `bugfighter.save` (`v: 1`). New save fields must be optional with safe defaults so old saves keep loading.

## Monetization (planned, not built)
The game will ship as a free-to-play version and a paid version. Before adding any reward, currency, unlock, upgrade or price, read and follow `docs/MONETIZATION.md`.

## Agent skills

### Issue tracker

Issues live in this repo's GitHub Issues and are managed with the `gh` CLI. See `docs/agents/issue-tracker.md`.

### Domain docs

Single-context: one `GLOSSARY.md` and `docs/adr/` at the repo root, created only when they're needed. See `docs/agents/domain.md`.
