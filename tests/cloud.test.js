// Cloud save merge rules and write behaviour, against a fake claude.ai db (the real one only exists
// inside the claude.ai viewer). Covers: first upload, a new device picking up real progress (and leaving the
// tutorial), newest-wins on a synced device, one write at a time, and no db = local only.
(async () => {
  const sleep = ms => new Promise(r => setTimeout(r, ms));
  const assert = (c, msg) => { if (!c) throw new Error('ASSERT: ' + msg); };
  const { cloud, save, Meta } = BF;
  const $ = id => document.getElementById(id);
  const deep = o => JSON.parse(JSON.stringify(o));
  const freeze = o => { Object.values(o).forEach(v => v && typeof v === 'object' && freeze(v)); return Object.freeze(o); };

  // Fake platform: one private doc per user; data() is frozen like the real one; writes are counted and slow.
  const makeApi = (uid, store) => {
    const doc = path => ({
      async get() { await sleep(20); const v = store[path]; return { exists: !!v, data: () => v && freeze(deep(v)) }; },
      async set(v) { store.writes = (store.writes || 0) + 1; store.inFlight = (store.inFlight || 0) + 1; store.maxInFlight = Math.max(store.maxInFlight || 0, store.inFlight); await sleep(60); store[path] = deep(v); store.inFlight--; },
    });
    return { use: async name => name === 'db' ? { doc } : name === 'user' ? { id: async () => uid } : null };
  };
  const path = uid => `data/users/${uid}/save`;
  const reset = () => { cloud.ref = null; cloud.uid = null; cloud.writing = false; cloud.dirty = false; clearTimeout(cloud.timer); cloud.timer = 0; };

  // 0) No platform (local file): stays local.
  await cloud.init(null);
  assert(cloud.status === 'local' && $('cloudTag').textContent === 'Saved on this device', 'local only without claude.ai');

  // 1) First sync on this browser, nothing in the cloud yet: uploads this device's save.
  const store = {};
  save.coins = 777; save.trophies.Ant = 40; save.updatedAt = 1000;
  await cloud.init(makeApi('u_A', store));
  assert(store[path('u_A')] && store[path('u_A')].save.coins === 777, 'uploaded local save');
  assert(cloud.status === 'saved' && localStorage.getItem('bugfighter.cloud') === 'u_A', 'status saved, browser marked');

  // 2) Synced browser, local change: persist() pushes after the debounce, one write at a time.
  store.writes = 0; store.maxInFlight = 0;
  // A real economy call (daily reward) persists; then a burst of extra saves must collapse into few writes.
  save.daily = ''; Meta.claimDaily(); for (let i = 0; i < 3; i++) { save.coins++; cloud.queue(); }
  await sleep(1700); for (let i = 0; i < 30 && (cloud.writing || cloud.timer); i++) await sleep(50);
  assert(store.writes >= 1 && store.writes <= 2 && store.maxInFlight === 1, `debounced, serialized writes (writes ${store.writes}, max in flight ${store.maxInFlight})`);
  assert(store[path('u_A')].save.coins === save.coins, 'cloud has latest coins');

  // 3) Synced browser, cloud is newer (played on another device): cloud wins.
  const other = deep(save); other.coins = 5000; other.updatedAt = save.updatedAt + 60000;
  store[path('u_A')] = { save: other, updatedAt: other.updatedAt };
  await cloud.pull();
  assert(save.coins === 5000, 'newer cloud save applied');
  save.trophies.Ant = 99; // must be mutable after applying a frozen snapshot
  assert(save.trophies.Ant === 99, 'applied save is not frozen');
  // ...and when this device is newer, it pushes instead.
  save.coins = 6000; save.updatedAt = Date.now() + 1e6;
  await cloud.pull();
  assert(store[path('u_A')].save.coins === 6000, 'newer local save pushed');

  // 4) A brand-new device (never synced with u_B) mid-tutorial: real cloud progress wins and the tutorial closes.
  reset(); localStorage.removeItem('bugfighter.cloud');
  const storeB = {};
  const real = deep(save); real.coins = 1234; real.level = 5; real.tutorialDone = true; real.sel = 'Roach'; real.updatedAt = 1;
  storeB[path('u_B')] = { save: real, updatedAt: 1 };
  for (const k of Object.keys(save)) delete save[k];
  Object.assign(save, { v: 1, coins: 150, xp: 0, level: 1, trophies: {}, lv: {}, sel: 'Ant', daily: '', box: 0, boxes: 0, wins: 0, sound: true, train: { meter: 'full', act: 'stand' }, tutorialDone: false, updatedAt: Date.now() });
  BF.startTutorial();
  assert(BF.mode() === 'tutorial', 'tutorial running on new device');
  await cloud.init(makeApi('u_B', storeB));
  assert(save.coins === 1234 && save.level === 5, 'new device took the cloud progress despite a newer timestamp');
  assert(BF.mode() !== 'tutorial' && !$('home').hidden, 'tutorial closed after cloud save says it is done');
  assert($('hName').textContent === 'ROACH', 'selected fighter restored from cloud');
  assert(storeB[path('u_B')].save.coins === 1234, 'cloud copy untouched');

  // 5) A never-synced device with MORE progress than the cloud keeps its own and uploads it.
  reset(); localStorage.removeItem('bugfighter.cloud');
  const storeC = { [path('u_C')]: { save: { ...deep(save), level: 1, xp: 0, trophies: {}, coins: 1 }, updatedAt: Date.now() + 1e7 } };
  save.level = 9;
  await cloud.init(makeApi('u_C', storeC));
  assert(save.level === 9 && storeC[path('u_C')].save.level === 9, 'more local progress wins and is uploaded');
  return { ok: true };
})()
