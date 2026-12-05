"use strict";
const test = require("node:test");
const assert = require("node:assert");
const http = require("node:http");
const { createApp, openDb } = require("../src/server");

async function start() {
  const clock = { t: Date.UTC(2026, 11, 1, 9, 0, 0) };
  const app = createApp({ db: openDb(":memory:"), now: () => clock.t, adminKey: "secret-key" });
  const server = http.createServer(app);
  await new Promise(r => server.listen(0, r));
  const base = `http://127.0.0.1:${server.address().port}`;
  const send = (device, events, extra = {}) => fetch(base + "/v1/events", { method: "POST", headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ device, store: "bazaar", version: "1.0.40", lang: "fa", events, ...extra }) }).then(async r => ({ status: r.status, body: await r.json() }));
  const report = (key = "secret-key", q = "") => fetch(base + "/admin/data?days=30" + q, { headers: { "X-Admin-Key": key } })
    .then(async r => ({ status: r.status, body: await r.json() }));
  return { clock, base, send, report, close: () => server.close() };
}

const DAY = 86400000;
const A = "aaaaaaaaaaaaaaaaaaaaaaaa", B = "bbbbbbbbbbbbbbbbbbbbbbbb", C = "cccccccccccccccccccccccc";

test("events are stored and the report counts players, returning players and levels", async () => {
  const s = await start();
  try {
    const t = s.clock.t;
    // Day 0: three players install. A wins levels 1-2, B fails level 2 twice, C plays level 1 once.
    assert.strictEqual((await s.send(A, [
      { t, n: "session_start", d: { level: 1, session: 1 } },
      { t, n: "level_start", l: 1 }, { t, n: "level_complete", l: 1 },
      { t, n: "level_start", l: 2 }, { t, n: "level_complete", l: 2 },
      { t, n: "purchase", l: 2, d: { product: "remove_ads", ok: true } },
      { t, n: "ad", d: { placement: "revive", completed: true } },
    ])).body.accepted, 7);
    await s.send(B, [{ t, n: "session_start", d: { level: 2 } }, { t, n: "level_start", l: 2 }, { t, n: "level_fail", l: 2 },
      { t, n: "level_start", l: 2 }, { t, n: "level_fail", l: 2 }, { t, n: "purchase", d: { product: "coins_1000", ok: false, reason: "Cancel: user closed" } }]);
    await s.send(C, [{ t, n: "session_start", d: { level: 1 } }, { t, n: "level_start", l: 1 }]);
    // Day 1: only A comes back.
    s.clock.t += DAY;
    await s.send(A, [{ t: s.clock.t, n: "session_start", d: { level: 3 } }]);
    // Day 5: report.
    s.clock.t += 4 * DAY;
    const r = (await s.report()).body;
    assert.strictEqual(r.totals.installs, 3);
    const cohort = r.cohorts.find(c => c.installs === 3);
    assert.strictEqual(cohort.d1, 1);
    assert.strictEqual(cohort.d3, 0);
    assert.strictEqual(cohort.d7, null); // day 7 hasn't come yet
    const l2 = r.levels.find(l => l.level === 2);
    assert.strictEqual(l2.players, 2);
    assert.strictEqual(l2.wins, 1);
    assert.strictEqual(l2.fails, 2);
    assert.strictEqual(l2.stopped, 1); // B stopped at level 2
    assert.strictEqual(r.levels.find(l => l.level === 1).stopped, 1); // C
    assert.deepStrictEqual(r.purchases.find(p => p.product === "remove_ads"), { product: "remove_ads", ok: 1, failed: 0 });
    assert.strictEqual(r.purchases.find(p => p.product === "coins_1000").failed, 1);
    assert.deepStrictEqual(r.purchaseFailures, [{ product: "coins_1000", reason: "Cancel: user closed", n: 1 }]);
    assert.strictEqual(r.ads[0].key, "revive");
    assert.strictEqual(r.daily.reduce((a, d) => a + d.installs, 0), 3);
  } finally { s.close(); }
});

test("test builds are left out unless asked for", async () => {
  const s = await start();
  try {
    await s.send(A, [{ t: s.clock.t, n: "session_start" }], { dev: true });
    await s.send(B, [{ t: s.clock.t, n: "session_start" }]);
    assert.strictEqual((await s.report()).body.totals.installs, 1);
    assert.strictEqual((await s.report("secret-key", "&dev=1")).body.totals.installs, 2);
  } finally { s.close(); }
});

test("bad input and wrong keys are refused", async () => {
  const s = await start();
  try {
    assert.strictEqual((await s.send("short", [])).status, 400);
    assert.strictEqual((await s.send(A, "nope")).status, 400);
    assert.strictEqual((await s.send(A, new Array(201).fill({ n: "x" }))).status, 400);
    // Bad event names are skipped, the rest accepted; a far-future time is replaced by the server time.
    const r = await s.send(A, [{ n: "Bad Name!" }, { n: "ok_event", t: s.clock.t + 100 * DAY }]);
    assert.strictEqual(r.body.accepted, 1);
    assert.strictEqual((await s.report("wrong")).status, 401);
    assert.strictEqual((await fetch(s.base + "/admin")).status, 200);
  } finally { s.close(); }
});

test("the dashboard is off without ADMIN_KEY", async () => {
  const app = createApp({ db: openDb(":memory:"), adminKey: "" });
  const server = http.createServer(app);
  await new Promise(r => server.listen(0, r));
  const base = `http://127.0.0.1:${server.address().port}`;
  try {
    assert.strictEqual((await fetch(base + "/admin")).status, 404);
    assert.strictEqual((await fetch(base + "/admin/data", { headers: { "X-Admin-Key": "" } })).status, 401);
  } finally { server.close(); }
});
