# Bug Fighter – Unity prototype (portrait, vs CPU)

## Browser demo (`web/index.html`)
A single-file HTML5 port of this prototype that runs on any phone or desktop browser, with no install.
It started as a port of the C# code (same 60 Hz fixed-step fight simulation, FSM, CPU AI and gesture recognizer) and is now
ahead of it: 19 bugs and the new input types below exist only in the browser version. Open `web/index.html` in a browser.
- Special-move inputs (swipe zone), 21 in total:
  - Traced shapes: quarter circles, half circle, circle, X, T, V, Z, star, uppercut motion (forward, down, down-forward),
    back-forward, down-up, zigzag, spiral, triangle and square. Closed shapes can start anywhere and go either direction.
  - Charge flicks: hold still for about 0.35 s, then flick forward or up.
  - Tap sequences: rapid taps (4 fast), drumroll (left, right, left, right halves) and tap, tap, hold.
- New fighters: Grasshopper (kicks), Pill Bug (charge moves, armored rolls), Hornet (rushdown with poison), Firefly
  (light-based zoner with slows) and Scorpion (grappler with a tail spear and a circle-motion command grab).
  Then Ladybug (armored counter-puncher, X-shape super), Butterfly (slowing dust zoner), Wasp (fragile, poison and a
  paralyzing grab) and Dragonfly (fastest flier, quick shots and dives). Ladybug and Butterfly are free; Wasp unlocks at
  30 trophies and Dragonfly at 56.
- Balance (browser only): health and power are tuned with a CPU-vs-CPU simulator, so every bug wins about 40-60% of its
  matches at CPU levels 0, 2 and 4. Run `BF_SHOW=1 node tests/run.mjs tests/balance.js` to get each bug's win rate and the
  lopsided matchups; keep a run under a minute (`BAL_N`, 30 matches per pairing) or the runner never gets the result.
- Punch/kick cooldown (browser only): every punch or kick puts all four buttons on a shared cooldown that grows with
  the venom meter, from 0.2 s when empty to 3.5 s when full, so a full meter pushes you toward the swipe specials.
  Specials and supers ignore it, and a weak-to-strong combo cancel still works. Tune it with `NORMAL_CD_*`.
- Stages (browser only): each fight picks an arena: Garden at golden hour, Midnight kitchen, Rainy puddle, Picnic blanket,
  Porch light and Frosty windowsill. Arcade runs use each once. Training and the tutorial stay in the garden. See `STAGES`.
- Worm boss (browser only): every 5 ranked fights (`BOSS_EVERY`), FIGHT! turns into BOSS FIGHT! against the Giant Worm in
  its burrow. It's one 90-second round against a slow worm with a huge health bar. It attacks rarely (Body Slam, armored; and
  Constrict, an unblockable grab you mash any button or swipe to break out of) and can't KO you. Beat it for a coin bonus and
  a Bug Box; if time runs out it burrows away and you're paid for the damage dealt. No trophies change either way.
- Touch: the same control pad as the Unity build. Keyboard: J/K punch, N/M kick, Space block, 1/2/3 specials, P pause.
- Extras over the Unity build: sound effects, a pause menu, trailing health bars and status tags.
  Projectiles keep flying after a KO instead of freezing in mid-air.
- `index.html#demo` runs endless CPU vs CPU matches (attract mode / soak test).
- Progression (saved in localStorage as `bugfighter.save`): trophies per bug (win +8, perfect round +2, loss -4),
  trophy unlocks (Spider 24, Stink Bug 48, Mantis 80), player XP and levels, coins, fighter upgrades to level 7
  (+6% health and damage per level), a Bug Box every 3 wins and a daily reward. The CPU's level and AI scale with your trophies.
- Screens: home lobby, fighter gallery, fighter details with stats and moves, VS intro, results with rewards, box opening.
- First launch runs a 4-step tutorial in a fight against a dummy: attack, block, special move, super. Each step makes
  the control you need glow. SKIP is always available, HOW TO (home, left) replays it, and finishing pays 50 coins
  once (`TUTORIAL_REWARD`). Players who already had progress before the tutorial existed don't get it forced on them.
- TRAIN (home, left): no clock, nobody gets KO'd, no rewards. Buttons at the top switch METER between FULL and
  CHARGE (charges normally), and DUMMY between STAND (still), MOVE (walks, no attacks) and ATTACK (fights back). Both
  choices are saved. The HUD shows the last move's startup/active/recovery frames and base damage. Leave with pause > Quit.
- ARCADE (home, right): 6 fights in a row against shuffled opponents, ending with Mantis as the boss. The CPU's AI goes
  from level 0 up to 4 and its level climbs every 2 fights. One loss ends the run. Clearing it pays 300 coins and a Bug Box;
  the best run is saved as `arcadeBest`. Normal trophies and XP still apply to each fight.

Cloud save: when played through the private claude.ai link, the save syncs to the player's claude.ai account
(private storage only that account can read), so progress carries between phone and PC. A browser that has
synced before takes the newest save; a browser that never has takes whichever save has more progress, so a fresh
tutorial on a new phone never wipes real progress. Opened as a local file, it saves on the device only. This is a
stand-in: before release it gets replaced by a real backend with accounts (see `cloud` in `web/index.html`).

Plans for a free-to-play and a paid version (not built yet): see `docs/MONETIZATION.md`.

## Android APK (playtesting)
`android/` wraps `web/index.html` in a full-screen WebView, so the APK always packs the current game. It needs JDK 17+
and the Android SDK (platform 35). Build with `gradle assembleDebug` in `android/` (Gradle 8.13, `JAVA_HOME` set, and
`android/local.properties` with `sdk.dir=`). Output: `android/app/build/outputs/apk/debug/app-debug.apk`, debug-signed.
Saves stay on the phone (cloud save only works in the claude.ai artifact). Back opens the pause menu during a fight.

## Setup (about 5 minutes)
1. Create a project in Unity 6 (or 2022.3 LTS) with the **Universal 2D** template.
2. Package Manager: make sure **Input System** is installed (say Yes to the restart prompt).
   TextMeshPro ships with Unity 6; on 2022.3 install it and accept "Import TMP Essentials" when asked.
3. Copy the `Assets/BugFighter` folder from this zip into your project's `Assets` folder.
4. Menu bar: **Bug Fighter > Setup Project (roster + scene)**. This generates 10 bugs, 70 move
   assets, the roster and `Assets/BugFighter/Scenes/Fight.unity`, and sets portrait orientation.
5. Set the Game view to a portrait phone size (e.g. 1080x1920) and press Play. Mouse works as touch.
6. Phone build: File > Build Settings > Android > Build And Run.

## How it plays
- Top 58% of the screen is the fight; the bottom 42% is controls.
- Movement is automatic: each bug walks to its own preferred range.
- Buttons: weak/strong punch, weak/strong kick, hold Block.
- Swipe zone: tap one of the three move cards to see numbered points, then trace that shape.
  Two specials are free; the super (third card) needs a full venom meter.
- Combos: a hit that connects can cancel upward, weak > strong > special > super.
- Blocking drains the guard bar; an empty guard breaks. Some moves are unblockable or armored.
- Best of 3 rounds, 60 seconds each. Wins unlock Spider (3), Stink Bug (6), Mantis (10).

## Tuning without code
Every bug is a `BugData` asset in `Assets/BugFighter/Data/Bugs`; every attack is a `MoveData`
asset in `Data/Moves` (startup/active/recovery frames, damage, hitbox, knockback, projectile,
poison, slow, armor, gesture shape). Edit them in the Inspector. "Rebuild Roster Assets"
regenerates the defaults and overwrites your edits.

## Code map
- `Scripts/Combat` – Fighter (FSM host), FighterStates, FightManager (fixed 60 Hz tick, hitbox vs
  hurtbox, hit-stop, rounds), AIBrain, Projectile, ComponentPool, CombatBox.
- `Scripts/Data` – ScriptableObjects and enums.
- `Scripts/UI` – ControlPad, GestureZone, GestureRecognizer/Library, HudView, MenuView.
- `Scripts/Presentation` – placeholder bug rig, camera, sparks, damage numbers, haptics.
- `Scripts/Game` – GameBootstrap (builds everything at runtime), Progress.
- `Editor` – the Bug Fighter menu.

## Differences from the written spec
- Camera zoom/shake and hit-stop are hand-written rather than Cinemachine/PrimeTween, so the
  project has no third-party dependencies to break. Hit-stop is a frame counter in the fixed tick.
- Haptics: install CandyCoded.HapticFeedback and add `BUGFIGHTER_CANDYCODED` to Scripting Define
  Symbols; without it heavy hits use the plain device vibration.
- No Jump state: movement is automatic and grounded. States are Idle, Walk, Block, Attack,
  Hitstun, Blockstun, Knockdown, GetUp, KO, Victory.
- Online play, accounts and matchmaking are not in this build. Fighters take input only through
  `BufferCommand` / `SetBlockHeld`, which is where a network brain plugs in.
