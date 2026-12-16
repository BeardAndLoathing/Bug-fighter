(async () => {
  const assert = (c, msg) => { if (!c) throw new Error('ASSERT: ' + msg); };
  const { save, Meta, start, step, trick, useItem, special, race, cost, LEVELS, CHARS } = SURF;
  const B = LEVELS.length - 1;
  const run = (secs, f) => { for (let i = 0; i < 60 * secs; i++) { f && f(); step(); } };
  assert(save.cash === 0 && !Meta.unlocked(1) && !Meta.unlocked(B), 'fresh save, only race 1 open');
  // No upgrades: race 1 finishes with a place and pays out.
  start(0); run(90);
  const r = race(); assert(r.over && r.place >= 1 && r.place <= 4, 'race ends with place ' + r.place);
  assert(save.cash > 0 && save.best[0] === r.place, 'paid and best recorded');
  // Tricks: jump and spin pays trick cash; landing mid-trick wipes out.
  start(0); const p = race().p; run(3.5);
  p.air = p.airT = 1.15; trick(); run(1.3);
  assert(race().tricks >= 1 && race().cash >= 5, 'landed trick paid');
  p.air = p.airT = .3; trick(); run(.5);
  assert(p.wipe > 0, 'wipeout when landing mid-trick');
  // Items: punch stuns the nearest rival, shield blocks one rock.
  start(0); run(4); const q = race().p, c = race().cpus[0];
  race().cpus.forEach(o => o.d = q.d + 50); c.d = q.d + 2; q.item = 'Punch'; useItem();
  assert(c.stun > 0 && !q.item, 'punch stuns rival');
  q.shield = 1; race().objs.push({ t: 'rock', d: q.d + .1, x: q.x, w: 1.3 }); const v0 = q.v; step();
  assert(!q.shield && q.v >= v0 * .9, 'shield blocks rock');
  // Specials: each surfer's ability needs a full meter and does its own thing.
  const sp = {};
  for (let i = 0; i < CHARS.length; i++) {
    save.char = i; start(1); run(3.5); const pp = race().p;
    special(); assert(pp.sp < 1 && !pp.ghost && !pp.air, 'special needs a full meter');
    pp.sp = 1; race().cpus.forEach(c => c.d = pp.d + 3); const d0 = pp.d; special();
    sp[CHARS[i].sp] = pp.sp === 0 && (pp.air > 1.5 || pp.ghost > 0 || race().cpus.every(c => c.stun > 0) || pp.d - d0 >= 15);
  }
  assert(Object.values(sp).length === 4 && Object.values(sp).every(Boolean), 'all 4 specials work: ' + JSON.stringify(sp));
  save.char = 0;
  // Lightning: a bolt that lands on you zaps you.
  const LI = LEVELS.findIndex(l => l.bolts); start(LI); run(3.5); const z = race().p;
  race().nb = 99; race().bolts.push({ d: z.d + z.v * .3, x: z.x, t: .3 }); run(.4);
  assert(z.wipe > 0, 'zapped by lightning');
  // Upgrades cost cash and cap at max.
  save.cash = 1e6; const c0 = cost(0);
  assert(Meta.upgrade('speed') && save.lv.speed === 1 && save.cash === 1e6 - c0, 'upgrade charges');
  for (let i = 0; i < 20; i++) Meta.upgrade('speed');
  assert(save.lv.speed === 10 && !Meta.upgrade('speed'), 'capped at 10');
  // Boss: unupgraded board loses to the tsunami, maxed board escapes.
  save.best = LEVELS.map(() => 1).slice(0, B); save.lv = { speed: 0, power: 0, grip: 0 };
  start(B); run(120); assert(race().over && race().place === 0, 'slow board swallowed');
  save.lv = { speed: 10, power: 10, grip: 10 };
  start(B); run(120); assert(race().over && race().place === 1, 'fast board escapes');
  return { ok: true };
})()
