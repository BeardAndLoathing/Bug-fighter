// Worm boss: shows up every BOSS_EVERY ranked fights, can't KO you, Constrict can be mashed out of,
// one long round, rewards by damage. Also: every stage draws without errors.
(async () => {
  const sleep = ms => new Promise(r => setTimeout(r, ms));
  const assert = (c, msg) => { if (!c) throw new Error('ASSERT: ' + msg); };
  const { fight, save, Meta, WORM, STAGES, input } = BF;
  const $ = id => document.getElementById(id);
  const run = n => { for (let i = 0; i < n; i++) fight.step(); };

  // Every stage renders, front and back, with fighters on it.
  $('playBtn').click(); $('vs').click();
  for (const st of STAGES) { fight.stage = st.id; BF.renderFight(0.016, 3.3); }
  BF.showHome();

  // Counter: 5 ranked fights, then FIGHT! turns into the boss fight.
  assert(Meta.bossIn() === 5 && $('playBtn').textContent === 'FIGHT!', 'starts 5 away');
  for (let i = 0; i < 5; i++) { $('playBtn').click(); $('vs').click(); assert(BF.mode() === 'ranked', 'ranked ' + i); fight.onMatchEnd(i % 2 === 0); await sleep(450); BF.showHome(); }
  assert(Meta.bossDue() && $('playBtn').textContent === 'BOSS FIGHT!', 'boss due after 5');
  $('playBtn').click();
  assert(BF.mode() === 'boss' && BF.nextStage() === 'burrow' && $('vsCLv').textContent === 'BOSS', 'boss VS screen');
  $('vs').click();
  const p = fight.player, w = fight.cpu;
  assert(w.data === WORM && fight.boss && w.maxHealth >= 500, 'worm with big health: ' + w.maxHealth);
  run(120);
  assert(fight.phase === 2 && fight.framesLeft > 80 * 60, 'one long round');

  // The worm can't KO the player.
  p.health = 1; w.buffer(5); run(200);
  assert(p.health >= 1 && fight.phase === 2, 'player survives the slam');

  // Constrict: held, squeezed, mashing frees you faster.
  run(200); while (p.state !== 0 && p.state !== 1) run(1);
  p.x = w.x - 1.6; w.buffer(6); let held = false;
  for (let i = 0; i < 80 && !held; i++) { run(1); held = p.squeeze > 0; }
  assert(held && p.state === 4, 'constrict grabbed the player');
  const left = p.squeeze; for (let i = 0; i < 5; i++) input.send(1);
  assert(p.squeeze <= left - 40, 'mashing loosens it: ' + left + ' -> ' + p.squeeze);
  for (let i = 0; i < 200 && p.squeeze > 0; i++) run(1); run(1);
  assert(p.squeeze === 0 && p.state !== 4, 'broke free');

  // Pound it down: single round, then the result shows the boss win and pays a box.
  const coins0 = save.coins, boxes0 = save.boxes, tro0 = Meta.trophies(BF.fight.player.data);
  w.health = 5; run(30); while (!p.isNeutral) run(1);
  p.meter = 0; p.x = w.x - 1.5; p.buffer(4);
  for (let i = 0; i < 400 && fight.phase === 2; i++) { run(1); if (p.isNeutral && fight.phase === 2) p.buffer(5); }
  assert(fight.cpu.health <= 0, 'worm KOed');
  run(200); await sleep(500);
  assert($('resTitle').textContent === 'WORM DOWN!', 'win title: ' + $('resTitle').textContent);
  assert(save.boxes === boxes0 + 1 && save.coins > coins0 + 200, 'boss bonus paid');
  assert(Meta.trophies(BF.fight.player.data) === tro0, 'no trophy change');
  assert(Meta.bossIn() === 5 && $('againBtn').textContent === 'FIGHT AGAIN', 'counter reset');

  // Timeout: it burrows away, you still get paid for damage.
  save.bossCount = 5; $('againBtn').click(); assert(BF.mode() === 'boss', 'boss again'); $('vs').click();
  run(120); fight.cpu.health -= 200; fight.framesLeft = 2; run(400); await sleep(500);
  assert($('resTitle').textContent === 'IT GOT AWAY!', 'escape title');
  assert(/\d+% OF ITS HEALTH/.test($('resNote').textContent), 'damage note: ' + $('resNote').textContent);
  return { ok: true };
})()
