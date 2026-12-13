// First launch runs the tutorial; each of the 4 steps advances on the right action; finishing pays
// once; skipping/quitting marks it done without paying; replays never pay again.
(async () => {
  const sleep = ms => new Promise(r => setTimeout(r, ms));
  const assert = (c, msg) => { if (!c) throw new Error('ASSERT: ' + msg); };
  const { fight, save, input } = BF;
  const $ = id => document.getElementById(id);
  const C = { PL: 1, SA: 5, SU: 7 };
  const coins0 = save.coins;

  // Fresh save: the tutorial starts by itself.
  assert(BF.mode() === 'tutorial' && save.tutorialDone === false, 'tutorial auto-starts on first launch');
  $('vs').click();
  for (let i = 0; i < 60 && fight.phase !== 2; i++) await sleep(100);
  assert(!$('tutBar').hidden && $('trainBar').hidden, 'tutorial bar shown, training bar hidden');
  const step = () => BF.tut().step;
  const waitStep = async n => { for (let i = 0; i < 40 && step() !== n; i++) await sleep(100); assert(step() === n, `reached step ${n + 1}, at ${step() + 1}`); };
  const coached = sel => document.querySelector(sel).classList.contains('coach');
  // Wait until the player can act, send the input, then step until the tutorial reacts.
  const act = doIt => {
    for (let i = 0; i < 180 && !fight.player.isNeutral; i++) fight.step();
    doIt();
    for (let i = 0; i < 30 && !BF.tut().passed; i++) fight.step();
  };

  // 1: attack.
  assert($('tutStep').textContent === '1/4' && coached('.btn.pl'), 'step 1 coaches attack buttons');
  act(() => input.send(C.PL));
  assert(BF.tut().passed, 'attack passes step 1');
  await waitStep(1);
  // 2: block an attack from the dummy.
  assert(coached('#block') && fight.dummy.act === 'attack', 'step 2 coaches block, dummy attacks');
  for (let i = 0; i < 60 * 40 && !BF.tut().passed; i++) { input.setBlock(true); fight.step(); }
  input.setBlock(false);
  assert(BF.tut().passed, 'blocking a hit passes step 2');
  await waitStep(2);
  // 3: special move (Ant's card 1 is Mandible Rush).
  assert(coached('#zoneWrap') && input.selected === 0 && fight.dummy.act === 'stand', 'step 3 coaches the swipe zone');
  act(() => input.traced(input.moves[0].gesture));
  assert(BF.tut().passed, 'special passes step 3');
  await waitStep(3);
  // 4: super with full meter (Ant's super is rapid taps).
  fight.step();
  assert(coached('.card[data-i="2"]') && fight.player.meter === 100, 'step 4 coaches the super card, meter full');
  act(() => input.traced(input.moves[2].gesture));
  assert(BF.tut().passed, 'super passes step 4');
  await sleep(1900);
  assert(!$('home').hidden && $('tutBar').hidden, 'back home after finishing');
  assert(save.tutorialDone && save.coins === coins0 + 50, 'done and paid 50 coins');
  assert(!document.querySelector('.coach'), 'no leftover highlights');

  // Replay from HOW TO, then skip: no second payment.
  $('tutBtn').click(); $('vs').click();
  assert(BF.mode() === 'tutorial', 'replay starts');
  $('tutSkip').click();
  assert(!$('home').hidden && save.coins === coins0 + 50, 'skip goes home, no extra coins');
  // Quit via pause during a replay also just goes home.
  $('tutBtn').click(); $('vs').click(); $('pauseBtn').click(); $('quitBtn').click();
  assert(!$('home').hidden && BF.mode() === 'ranked', 'quit goes home and leaves tutorial mode');
  return { ok: true };
})()
