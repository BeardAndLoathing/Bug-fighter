// Every special move's input is recognized: traced shapes (incl. jitter, closed shapes started
// mid-way and drawn backwards), charge flicks, tap sequences. Also draws every fighter in every state.
(async () => {
  const sleep = ms => new Promise(r => setTimeout(r, ms));
  const assert = (c, msg) => { if (!c) throw new Error('ASSERT: ' + msg); };
  const { ROSTER, KEYPOINTS, G, recognize, resample, CHARGE_SHAPES, TAP_SHAPES, CLOSED_SHAPES, GESTURE_NAMES, input, fight } = BF;
  const $ = id => document.getElementById(id);
  const isStroke = s => !CHARGE_SHAPES.has(s) && !TAP_SHAPES.has(s);
  let rnd = 7; const rand = () => (rnd = (rnd * 16807) % 2147483647) / 2147483647;

  // 1) Every move has a known input with a name and guide.
  const used = new Set();
  for (const b of ROSTER) for (const m of [b.SA, b.SB, b.SU]) {
    assert(m.gesture > 0 && GESTURE_NAMES[m.gesture], `${b.name} ${m.name} has a named input`);
    used.add(m.gesture);
  }

  // 2) Traced shapes: 30 noisy attempts each, per fighter, only against that fighter's own shapes.
  let strokes = 0;
  for (const b of ROSTER) {
    const shapes = [b.SA, b.SB, b.SU].map(m => m.gesture).filter(isStroke);
    for (const s of shapes) {
      for (let n = 0; n < 30; n++) {
        let pts = resample(KEYPOINTS[s], 40);
        if (CLOSED_SHAPES.has(s)) {
          const start = Math.floor(rand() * 39);
          pts = pts.slice(start, 39).concat(pts.slice(0, start + 1));
          if (n % 2) pts.reverse();
        }
        const scale = 90 + rand() * 60, rot = (rand() - 0.5) * 0.25;
        pts = pts.map(([x, y]) => {
          const rx = x * Math.cos(rot) - y * Math.sin(rot), ry = x * Math.sin(rot) + y * Math.cos(rot);
          return [rx * scale + (rand() - 0.5) * 8, ry * scale + (rand() - 0.5) * 8];
        });
        const r = recognize(pts, shapes);
        assert(r.shape === s, `${b.name}: ${GESTURE_NAMES[s]} attempt ${n} read as ${GESTURE_NAMES[r.shape] || 'nothing'} (score ${r.score.toFixed(3)})`);
        strokes++;
      }
    }
  }

  // 3) Real pointer input in training, through the swipe zone.
  const zone = $('zone');
  const zr = () => zone.getBoundingClientRect();
  const at = (fx, fy) => { const r = zr(); return { clientX: r.left + r.width * fx, clientY: r.top + r.height * fy }; };
  let pid = 10;
  const ev = (type, p, id) => zone.dispatchEvent(new PointerEvent(type, { pointerId: id, bubbles: true, ...p }));
  const tap = async (fx, holdMs = 40) => { const id = pid++, p = at(fx, 0.5); ev('pointerdown', p, id); await sleep(holdMs); ev('pointerup', p, id); await sleep(70); };
  const stroke = async (path, holdMs = 0) => {
    const id = pid++; ev('pointerdown', at(...path[0]), id); await sleep(holdMs);
    const pts = resample(path, 24);
    for (const q of pts) { ev('pointermove', at(...q), id); await sleep(8); }
    ev('pointerup', at(...path[path.length - 1]), id); await sleep(60);
  };
  const play = async name => {
    BF.setChosen(ROSTER.find(b => b.name === name));
    $('pauseBtn').hidden || ($('pauseBtn').click(), $('quitBtn').click());
    BF.showHome(); $('trainBtn').click(); $('vs').click();
    for (let i = 0; i < 60 && fight.phase !== 2; i++) await sleep(100); // wait out the ROUND 1 / FIGHT intro
    assert(fight.player.data.name === name, 'playing ' + name);
  };
  const expect = (moveName, label) => { assert(input.feedback === moveName && now() < input.feedbackUntil, `${label}: feedback "${input.feedback}"`); input.feedback = ''; };
  const now = () => performance.now() / 1000;
  // zone fractions, y down: start at x 0.3, flick to 0.8 (forward) / y 0.8 -> 0.2 (up)
  await play('Pill Bug');
  await stroke([[0.3, 0.5], [0.8, 0.5]], 450); expect('Ball Roll', 'charge forward');
  await stroke([[0.5, 0.8], [0.5, 0.2]], 450); expect('Shell Bounce', 'charge up');
  await stroke([[0.3, 0.5], [0.8, 0.5]], 0); assert(input.feedback === 'Try again', 'flick without hold is not a charge'); input.feedback = '';
  await play('Hornet');
  for (let i = 0; i < 4; i++) await tap(0.5); expect('Stinger Jab', 'rapid taps');
  await tap(0.5); await tap(0.5); await tap(0.5, 500); expect('Venom Barrage', 'tap tap hold');
  await play('Termite');
  for (const x of [0.25, 0.75, 0.25, 0.75]) await tap(x); expect('Wood Chipper', 'drumroll');
  await tap(0.25); await tap(0.75); await tap(0.75); await tap(0.25); assert(input.feedback === '', 'wrong drum order does nothing');
  await play('Beetle');
  await stroke([[0.2, 0.25], [0.5, 0.25], [0.5, 0.52], [0.8, 0.8]]); expect('Horn Toss', 'uppercut motion via pointer');

  // 4) Draw every fighter in every state and every attack (catches drawing errors in new looks).
  const cv = document.createElement('canvas'); cv.width = 200; cv.height = 200; const ctx = cv.getContext('2d');
  for (const b of ROSTER) {
    const f = { data: b, facing: 1, frame: 3, poisonFrames: 0, slowFrames: 0, flash: 0, isPlayer: true, effStartup: 4 };
    for (const st of Object.values({ Idle: 0, Walk: 1, Block: 2, Hitstun: 4, Knockdown: 6, GetUp: 7, KO: 8, Victory: 9 })) { f.state = st; ctx.setTransform(60, 0, 0, -60, 100, 190); drawBug(ctx, f, 1.2); }
    for (const m of [b.PL, b.PH, b.KL, b.KH, b.SA, b.SB, b.SU]) { f.state = 3; f.move = m; for (const fr of [1, 6, 14]) { f.frame = fr; ctx.setTransform(60, 0, 0, -60, 100, 190); drawBug(ctx, f, 1.2); } }
  }
  return { ok: true, fighters: ROSTER.length, inputsUsed: used.size, strokeAttempts: strokes };
})()
