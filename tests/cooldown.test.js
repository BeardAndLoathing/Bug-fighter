// Punch/kick cooldown: shared by all four buttons, grows with venom, specials ignore it.
(async () => {
  const assert = (c, msg) => { if (!c) throw new Error('ASSERT: ' + msg); };
  const { fight, save } = BF;
  const $ = id => document.getElementById(id);
  save.train.meter = 'charge'; save.train.act = 'stand';
  $('trainBtn').click(); $('vs').click();
  const p = fight.player;
  const run = n => { for (let i = 0; i < n; i++) fight.step(); };
  const waitIdle = () => { for (let i = 0; i < 600 && !(p.isNeutral && p.normalCd === 0); i++) fight.step(); };
  run(200); // past the intro
  assert(fight.phase !== 0, 'fight running');

  // Empty meter: short cooldown.
  p.meter = 0; waitIdle(); p.meter = 0;
  p.buffer(1); run(1);
  assert(p.state === 3 && p.normalCdMax === 12, 'empty-meter cooldown is short: ' + p.normalCdMax);

  // Full meter: long cooldown, and it's shared by all four buttons.
  waitIdle(); p.meter = 100;
  p.buffer(1); run(1);
  const full = p.normalCdMax;
  assert(full === 210, 'full-meter cooldown is long: ' + full);
  run(40); // the jab is over, cooldown still running
  assert(p.isNeutral && p.normalCd > 100, 'still cooling: ' + p.normalCd);
  for (const cmd of [1, 2, 3, 4]) { p.buffer(cmd); run(2); assert(p.state !== 3, 'button ' + cmd + ' blocked while cooling'); }

  // Half meter sits in between.
  waitIdle(); p.meter = 50; p.buffer(3); run(1);
  assert(p.normalCdMax > 12 && p.normalCdMax < 210, 'half meter in between: ' + p.normalCdMax);

  // Specials aren't affected by the cooldown.
  waitIdle(); p.meter = 100; p.buffer(2); run(1);
  run(40); assert(p.normalCd > 0 && p.isNeutral, 'cooling again');
  p.buffer(5); run(1);
  assert(p.state === 3 && p.move === p.data.SA, 'special goes through during cooldown');

  // A press near the end of the cooldown stays buffered and fires when it ends.
  waitIdle(); p.meter = 0; p.buffer(1); run(1);
  run(8); while (!p.isNeutral) run(1);
  if (p.normalCd > 0) { p.buffer(3); run(p.normalCd + 1); assert(p.state === 3 && p.move === p.data.KL, 'buffered press fires'); }

  // The CPU follows the same rule.
  assert(typeof fight.cpu.normalCd === 'number', 'cpu has a cooldown too');
  return { ok: true, full };
})()
