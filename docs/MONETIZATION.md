# Monetization: plan for later, not built yet

Bug Fighter will ship in two versions: a **free-to-play** version and a **paid** version, with upgrades and other items for sale. None of this is built yet. This note lists the rules that the progression work done now follows, so that adding sales later doesn't mean a rewrite.

## Rules for progression code being written now
- **Every economy change goes through `Meta`** in `web/index.html`: `matchResult`, `openBox`, `claimDaily`, `upgrade`, plus `arcadeStep` for the arcade prize. The UI never edits `save.coins`, levels or unlocks directly. A store, an ad reward or a purchase becomes one more `Meta` function.
- **Prices and rewards are named constants** (`BOX_WINS`, `MAX_LV`, `POWER_STEP`, `ARCADE_PRIZE`, the upgrade cost formula). Don't put numbers inside UI strings, so prices can be tuned or loaded from a server later.
- **`coins` is the earned (soft) currency.** A bought (premium) currency, when it comes, gets its own save field. Never reuse `coins` for it.
- **Version the save format.** It's `v: 1` right now. New optional fields (`arcadeBest`, `train`) default safely, so old saves still load. Bump `v` and add a migration step when a field changes meaning.
- **One switch for "owns the paid version."** When it exists, check it through a single `Meta.isPremium()` and never scatter checks around the code.

## Before anything is sold
- **The save lives in `localStorage`, so players can edit it.** Paid items need accounts and server-checked receipts before launch, or purchases can be faked. Ranked trophies and any online play need the same protection.
- **Where to sell:** browser payments and the app stores have different rules. The Apple and Google stores require their own in-app purchase systems for digital goods. Decide this before building a store.

## Open design questions (not decided)
- Should paid upgrades raise stats (fighters gain +6% per level now), or only be cosmetic or save time? This affects fairness in any player-vs-player mode.
- What exactly does the paid version add: all fighters unlocked, no ads, a bonus currency each month?
- Do Arcade and Training stay free in both versions?
