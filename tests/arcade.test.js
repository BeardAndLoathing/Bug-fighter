(async () => {
  const sleep = ms => new Promise(r => setTimeout(r, ms));
  const assert = (c, msg) => { if (!c) throw new Error('ASSERT: ' + msg); };
  const { fight, save } = BF;
  const $ = id => document.getElementById(id);
  assert(save.arcadeBest === undefined, 'old-style save has no arcadeBest and still loads');
  $('arcadeBtn').click();
  const a = BF.arcade();
  assert(BF.mode() === 'arcade', 'mode arcade');
  assert(a.ladder.length === 6 && a.ladder[5].name === 'Mantis', 'ladder of 6 ending with Mantis');
  assert(new Set(a.ladder.map(b => b.name)).size === 6, 'no repeated opponents');
  const seen = [];
  // Win 5 fights by forcing the match result, then play the boss for real until it ends.
  for (let rung = 0; rung < 6; rung++) {
    $('vs').click();
    assert(fight.cpu.data === a.ladder[rung], `rung ${rung} opponent matches ladder`);
    seen.push({ rung, cpu: fight.cpu.data.name, cLv: fight.cpu.lv, block: +fight.ai.blockChance.toFixed(2), tag: $('vsTag').textContent });
    fight.onMatchEnd(true);
    await sleep(500);
    assert(!$('result').hidden, 'result shown');
    if (rung < 5) { assert($('againBtn').textContent === 'NEXT FIGHT', 'next fight label'); $('againBtn').click(); }
  }
  const coinsAfter = save.coins, boxesAfter = save.boxes;
  assert(a.over && a.rung === 6, 'cleared');
  assert(save.arcadeBest === 6, 'best = 6');
  assert($('againBtn').textContent === 'NEW RUN', 'new run label');
  assert($('resNote').textContent.includes('ARCADE CLEARED'), 'cleared note: ' + $('resNote').textContent);
  // New run, lose the first fight.
  $('againBtn').click();
  const b = BF.arcade();
  assert(b !== a && b.rung === 0, 'fresh run');
  $('vs').click(); fight.onMatchEnd(false); await sleep(500);
  assert(b.over && save.arcadeBest === 6, 'loss ends run, best kept');
  assert($('resNote').textContent.includes('RUN OVER'), 'run over note');
  // A real simulated arcade fight runs to the end without errors.
  $('againBtn').click(); $('vs').click();
  let n = 0; while (fight.phase !== 4 && n++ < 60 * 400) fight.step();
  assert(fight.phase === 4, 'real arcade fight ended');
  await sleep(500);
  // Ranked resets the button label.
  $('homeBtn').click(); $('playBtn').click(); $('vs').click(); fight.onMatchEnd(true); await sleep(500);
  assert($('againBtn').textContent === 'FIGHT AGAIN', 'ranked label restored');
  return { ok: true, seen, coinsAfter, boxesAfter, best: save.arcadeBest };
})()
