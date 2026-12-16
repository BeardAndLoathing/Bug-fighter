(async () => {
  const assert = (c, msg) => { if (!c) throw new Error('ASSERT: ' + msg); };
  const { save, Meta, start, step, trick, race, cost } = SURF;
  const run = (secs, f) => { for (let i = 0; i < 60 * secs; i++) { f && f(); step(); } };
  assert(save.cash === 0 && !Meta.unlocked(1) && !Meta.unlocked(3), 'fresh save, only race 1 open');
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
  // Upgrades cost cash and cap at max.
  save.cash = 1e6; const c0 = cost(0);
  assert(Meta.upgrade('speed') && save.lv.speed === 1 && save.cash === 1e6 - c0, 'upgrade charges');
  for (let i = 0; i < 20; i++) Meta.upgrade('speed');
  assert(save.lv.speed === 10 && !Meta.upgrade('speed'), 'capped at 10');
  // Boss: unupgraded board loses to the tsunami, maxed board escapes.
  save.best = [1, 1, 1]; save.lv = { speed: 0, power: 0, grip: 0 };
  start(3); run(120); assert(race().over && race().place === 0, 'slow board swallowed');
  save.lv = { speed: 10, power: 10, grip: 10 };
  start(3); run(120); assert(race().over && race().place === 1, 'fast board escapes');
  return { ok: true };
})()
