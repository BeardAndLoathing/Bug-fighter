(async () => {
  const sleep = ms => new Promise(r => setTimeout(r, ms));
  const assert = (c, msg) => { if (!c) throw new Error('ASSERT: ' + msg); };
  const { fight, save, Meta } = BF;
  const $ = id => document.getElementById(id);
  const tro0 = Meta.total(), coins0 = save.coins, xp0 = save.xp;
  assert(save.train.meter === 'full' && save.train.act === 'stand', 'defaults full/stand');
  $('trainBtn').click(); $('vs').click();
  assert(BF.mode() === 'training' && fight.dummy === save.train, 'training dummy uses save.train');
  assert(!$('trainBar').hidden, 'options bar visible');
  assert($('tbMeter').textContent === 'METER: FULL' && $('tbDummy').textContent === 'DUMMY: STAND', 'labels');
  const p = fight.player, c = fight.cpu;
  const run = (secs, f) => { for (let i = 0; i < 60 * secs; i++) { f && f(i); fight.step(); } };
  // STAND: dummy doesn't move or attack, even while the player walks away.
  run(3); const x0 = c.x;
  let attacked = false, moved = false;
  run(10, i => { if (c.state === 3) attacked = true; if (Math.abs(c.x - x0) > 0.01 && c.state !== 4 && c.state !== 6) moved = true; });
  assert(!attacked && !moved, 'stand: no attack, no walk');
  assert(p.meter === 100, 'full meter');
  // Hit it a lot: never goes down, no round end.
  run(30, i => { if (i % 20 === 0) p.buffer(4); });
  assert(fight.round === 1 && c.health > 0, 'dummy survives');
  assert(fight.lastMove && fight.lastMove.name === 'Kick Heavy', 'lastMove tracked');
  // METER -> CHARGE: drops to 0 and charges from hits.
  $('tbMeter').click();
  assert(save.train.meter === 'charge' && p.meter === 0 && $('tbMeter').textContent === 'METER: CHARGE', 'charge mode');
  run(5, i => { if (i % 20 === 0) p.buffer(1); });
  assert(p.meter > 0 && p.meter <= 100, 'meter charged to ' + p.meter);
  // DUMMY -> MOVE: walks, never attacks.
  $('tbDummy').click(); assert(save.train.act === 'move', 'move');
  attacked = false; const walkStates = new Set();
  run(10, () => { walkStates.add(c.state); if (c.state === 3) attacked = true; });
  assert(!attacked, 'move: no attacks');
  // DUMMY -> ATTACK: attacks; player can't be KO'd either.
  $('tbDummy').click(); assert(save.train.act === 'attack', 'attack');
  attacked = false;
  run(60, () => { if (c.state === 3) attacked = true; });
  assert(attacked, 'attack: dummy attacked');
  assert(fight.round === 1 && p.health > 0, 'player never KOd in training');
  // Cycles back to STAND.
  $('tbDummy').click(); assert(save.train.act === 'stand', 'cycle back to stand');
  assert(Meta.total() === tro0 && save.coins === coins0 && save.xp === xp0, 'no rewards');
  // Options persisted.
  const stored = JSON.parse(localStorage.getItem('bugfighter.save'));
  assert(stored.train.meter === 'charge' && stored.train.act === 'stand', 'persisted');
  await sleep(300);
  $('pauseBtn').click(); $('quitBtn').click();
  assert(!$('home').hidden && $('trainBar').hidden, 'home, bar hidden');
  // Ranked still ends normally and has no dummy.
  $('playBtn').click(); $('vs').click();
  assert(fight.dummy === null && $('trainBar').hidden, 'ranked not dummy');
  let n = 0; while (fight.phase !== 4 && n++ < 60 * 400) fight.step();
  assert(fight.phase === 4, 'ranked match ended');
  return { ok: true, walkStates: [...walkStates], meterAfterCharge: 'ok' };
})()
