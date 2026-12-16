(async () => {
  const assert = (c, msg) => { if (!c) throw new Error('ASSERT: ' + msg); };
  const { fight, ROSTER, Meta } = BF;
  const names = ['Ladybug', 'Butterfly', 'Wasp', 'Dragonfly'];
  for (const n of names) {
    const b = ROSTER.find(x => x.name === n);
    assert(b, n + ' is in the roster');
    assert(b.SA && b.SB && b.SU && b.SU.tier === 4, n + ' has two specials and a super');
    assert(Meta.unlockAt(b) >= 0 && Meta.rarity(b), n + ' has unlock data');
  }
  // Every new bug plays a full CPU-vs-CPU match against another new bug without errors.
  const onEnd = fight.onMatchEnd; fight.onMatchEnd = null;
  for (let i = 0; i < names.length; i++) {
    fight.startMatch(ROSTER.find(x => x.name === names[i]), ROSTER.find(x => x.name === names[(i + 1) % names.length]), { ai: 2 });
    fight.playerAI = new AIBrain(); fight.playerAI.bind(fight.player, 2);
    let k = 0; while (fight.phase !== Phase.MatchEnd && k++ < 60 * 60 * 5) fight.step();
    assert(fight.phase === Phase.MatchEnd, names[i] + ' match finished');
  }
  fight.onMatchEnd = onEnd; fight.playerAI = null; fight.stop();
  BF.showRoster(); await new Promise(r => setTimeout(r, 300)); // the gallery draws every bug, new wings included
  return { ok: true };
})()
