// Balance report (not part of the test suite): every bug fights every other bug, CPU vs CPU, and the
// result is each bug's win rate. Run: BF_SHOW=1 BF_TIMEOUT=900 node tests/run.mjs tests/balance.js
// Knobs: window.BAL_N (matches per pairing, default 30; keep a run under ~1 minute or the runner never gets the result), window.BAL_AI (AI level for both sides, default 2).
(async () => {
  const { fight, ROSTER } = BF;
  const N = window.BAL_N || 30, AI = window.BAL_AI ?? 2;
  const onEnd = fight.onMatchEnd; fight.onMatchEnd = null; // no rewards or screens during the sim
  const wins = {}, games = {}, pair = {};
  for (const b of ROSTER) { wins[b.name] = 0; games[b.name] = 0; }
  const t0 = performance.now();
  for (let i = 0; i < ROSTER.length; i++) for (let j = i + 1; j < ROSTER.length; j++) {
    const A = ROSTER[i], B = ROSTER[j]; let aw = 0;
    for (let n = 0; n < N; n++) {
      const [p, c] = n % 2 ? [B, A] : [A, B]; // alternate sides
      hud.calls.length = 0; hud.words.length = 0; // nothing is drawn during the sim, so these would pile up
      fight.startMatch(p, c, { pLv: 1, cLv: 1, ai: AI });
      fight.playerAI = new AIBrain(); fight.playerAI.bind(fight.player, AI);
      let k = 0; while (fight.phase !== Phase.MatchEnd && k++ < 60 * 60 * 5) fight.step();
      const pWon = fight.pWins > fight.cWins;
      if ((p === A) === pWon) aw++;
    }
    wins[A.name] += aw; wins[B.name] += N - aw; games[A.name] += N; games[B.name] += N;
    pair[`${A.name} v ${B.name}`] = Math.round(100 * aw / N);
  }
  fight.onMatchEnd = onEnd; fight.playerAI = null; fight.stop();
  const rate = Object.fromEntries(ROSTER.map(b => [b.name, Math.round(100 * wins[b.name] / games[b.name])]).sort((a, b) => b[1] - a[1]));
  const lopsided = Object.entries(pair).filter(([, v]) => v >= 75 || v <= 25).map(([k, v]) => `${k}: ${v}%`);
  return { ok: true, N, AI, seconds: Math.round((performance.now() - t0) / 1000), rate: JSON.stringify(rate), lopsided };
})()
