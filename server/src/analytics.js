// Game analytics on our own server: the game sends its events in batches (POST /v1/events) and the
// dashboard (GET /admin, protected by ADMIN_KEY) shows installs, daily players, returning players and
// the levels where players stop. Devices are random ids made by the game, not phone ids.
"use strict";

const crypto = require("node:crypto");
const rush = require("./rush");

const MAX_EVENTS = 200;      // per batch
const MAX_DATA = 1000;       // characters of JSON per event
const BATCHES_PER_IP_HOUR = 240;

function createTables(db) {
  db.exec(`
    CREATE TABLE IF NOT EXISTS devices (
      device TEXT PRIMARY KEY, first_day INTEGER NOT NULL, last_day INTEGER NOT NULL,
      store TEXT, version TEXT, lang TEXT, dev INTEGER NOT NULL DEFAULT 0, level INTEGER NOT NULL DEFAULT 0);
    CREATE TABLE IF NOT EXISTS active (device TEXT NOT NULL, day INTEGER NOT NULL, sessions INTEGER NOT NULL DEFAULT 0,
      PRIMARY KEY (device, day));
    CREATE TABLE IF NOT EXISTS events (id INTEGER PRIMARY KEY, device TEXT NOT NULL, day INTEGER NOT NULL, ts INTEGER NOT NULL,
      name TEXT NOT NULL, level INTEGER, data TEXT);
    CREATE INDEX IF NOT EXISTS events_day ON events (day, name);
    CREATE INDEX IF NOT EXISTS events_name ON events (name, level);
    CREATE INDEX IF NOT EXISTS active_day ON active (day);
    CREATE INDEX IF NOT EXISTS devices_first ON devices (first_day);
  `);
}

const text = (v, max) => (typeof v === "string" ? v.slice(0, max) : "");

function createAnalytics({ db, now, offset, adminKey = "", keepDays = 120 }) {
  createTables(db);
  const batches = new Map(); // ip -> [times]
  const q = {
    device: db.prepare("SELECT first_day, last_day, level FROM devices WHERE device = ?"),
    addDevice: db.prepare("INSERT INTO devices (device, first_day, last_day, store, version, lang, dev, level) VALUES (?, ?, ?, ?, ?, ?, ?, ?)"),
    setDevice: db.prepare("UPDATE devices SET first_day = ?, last_day = ?, store = ?, version = ?, lang = ?, dev = ?, level = ? WHERE device = ?"),
    active: db.prepare("INSERT INTO active (device, day, sessions) VALUES (?, ?, ?) ON CONFLICT (device, day) DO UPDATE SET sessions = sessions + excluded.sessions"),
    event: db.prepare("INSERT INTO events (device, day, ts, name, level, data) VALUES (?, ?, ?, ?, ?, ?)"),
    purge: db.prepare("DELETE FROM events WHERE day < ?"),
  };

  /** POST /v1/events {device, store, version, lang, dev, events: [{t, n, l, d}]} */
  function ingest(body, ip) {
    const t0 = now();
    const recent = (batches.get(ip) || []).filter(t => t0 - t < 3600 * 1000);
    if (recent.length >= BATCHES_PER_IP_HOUR) return [429, { error: "too_many" }];
    recent.push(t0); batches.set(ip, recent);
    if (batches.size > 50000) batches.clear();

    const device = body.device;
    if (typeof device !== "string" || !/^[A-Za-z0-9_-]{16,64}$/.test(device)) return [400, { error: "bad_device" }];
    if (!Array.isArray(body.events) || body.events.length > MAX_EVENTS) return [400, { error: "bad_events" }];

    let minDay = Infinity, maxDay = -Infinity, maxLevel = 0, accepted = 0;
    const sessions = new Map(); // day -> sessions started that day (every day with an event is in here)
    db.exec("BEGIN");
    try {
      for (const e of body.events) {
        if (!e || typeof e.n !== "string" || !/^[a-z0-9_]{1,32}$/.test(e.n)) continue;
        // Events can wait on the phone while it is offline: use their own time if it is believable.
        const ts = Number.isFinite(e.t) && e.t > t0 - 30 * 86400000 && e.t < t0 + 3600000 ? Math.floor(e.t) : t0;
        const day = rush.dayOf(ts, offset);
        const level = Number.isInteger(e.l) && e.l >= 0 && e.l < 100000 ? e.l : null;
        let data = null;
        if (e.d && typeof e.d === "object" && !Array.isArray(e.d)) {
          data = JSON.stringify(e.d);
          if (data.length > MAX_DATA) data = null;
        }
        q.event.run(device, day, ts, e.n, level, data);
        accepted++;
        minDay = Math.min(minDay, day); maxDay = Math.max(maxDay, day);
        if (!sessions.has(day)) sessions.set(day, 0);
        if (e.n === "session_start") {
          sessions.set(day, (sessions.get(day) || 0) + 1);
          if (e.d && Number.isInteger(e.d.level)) maxLevel = Math.max(maxLevel, e.d.level);
        }
        if (level !== null && e.n.startsWith("level_")) maxLevel = Math.max(maxLevel, e.n === "level_complete" ? level + 1 : level);
      }
      if (accepted > 0) {
        for (const [d, n] of sessions) q.active.run(device, d, n);
        const store = text(body.store, 16), version = text(body.version, 16), lang = text(body.lang, 4), dev = body.dev ? 1 : 0;
        const old = q.device.get(device);
        if (!old) q.addDevice.run(device, minDay, maxDay, store, version, lang, dev, maxLevel);
        else q.setDevice.run(Math.min(old.first_day, minDay), Math.max(old.last_day, maxDay), store, version, lang, dev,
          Math.max(old.level, maxLevel), device);
      }
      db.exec("COMMIT");
    } catch (err) {
      db.exec("ROLLBACK");
      throw err;
    }
    return { ok: true, accepted };
  }

  function isAdmin(key) {
    if (!adminKey || typeof key !== "string") return false;
    const a = Buffer.from(key), b = Buffer.from(adminKey);
    return a.length === b.length && crypto.timingSafeEqual(a, b);
  }

  /** The numbers for the dashboard, for the last `days` days. Development builds are left out unless dev is true. */
  function report(days = 30, dev = false) {
    days = Math.min(365, Math.max(1, Math.floor(days) || 30));
    const today = rush.dayOf(now(), offset), from = today - days + 1;
    const devFilter = dev ? "" : "AND d.dev = 0";
    const all = (sql, ...args) => db.prepare(sql).all(...args);
    const one = (sql, ...args) => db.prepare(sql).get(...args);

    const newBy = new Map(all(`SELECT first_day AS day, COUNT(*) AS n FROM devices d WHERE first_day >= ? ${devFilter} GROUP BY first_day`, from).map(r => [r.day, r.n]));
    const activeBy = new Map(all(`SELECT a.day, COUNT(*) AS n, SUM(a.sessions) AS s FROM active a JOIN devices d ON d.device = a.device
      WHERE a.day >= ? ${devFilter} GROUP BY a.day`, from).map(r => [r.day, r]));
    const daily = [];
    for (let day = from; day <= today; day++) {
      const a = activeBy.get(day);
      daily.push({ day, date: dateOf(day), installs: newBy.get(day) || 0, players: a ? a.n : 0, sessions: a ? a.s : 0 });
    }

    // Returning players: of the players who installed on a day, how many played again 1, 3 and 7 days later.
    const cohorts = all(`SELECT d.first_day AS day, COUNT(*) AS installs,
        SUM(EXISTS (SELECT 1 FROM active a WHERE a.device = d.device AND a.day = d.first_day + 1)) AS d1,
        SUM(EXISTS (SELECT 1 FROM active a WHERE a.device = d.device AND a.day = d.first_day + 3)) AS d3,
        SUM(EXISTS (SELECT 1 FROM active a WHERE a.device = d.device AND a.day = d.first_day + 7)) AS d7
      FROM devices d WHERE d.first_day >= ? ${devFilter} GROUP BY d.first_day ORDER BY d.first_day DESC`, from)
      .map(r => ({ day: r.day, date: dateOf(r.day), installs: r.installs,
        d1: r.day + 1 <= today ? r.d1 : null, d3: r.day + 3 <= today ? r.d3 : null, d7: r.day + 7 <= today ? r.d7 : null }));

    // Levels: who started, won and failed each level, and how many players stopped there
    // (their highest level is this one and they have not played for 3 days).
    const levelRows = all(`SELECT e.level,
        COUNT(DISTINCT CASE WHEN e.name = 'level_start' THEN e.device END) AS players,
        SUM(e.name = 'level_start') AS starts,
        SUM(e.name = 'level_complete') AS wins,
        SUM(e.name = 'level_fail') AS fails,
        SUM(e.name = 'level_quit') AS quits
      FROM events e JOIN devices d ON d.device = e.device
      WHERE e.day >= ? AND e.level BETWEEN 1 AND 1000 AND e.name IN ('level_start','level_complete','level_fail','level_quit') ${devFilter}
      GROUP BY e.level ORDER BY e.level`, from);
    const stopped = new Map(all(`SELECT level, COUNT(*) AS n FROM devices d WHERE last_day <= ? AND first_day >= ? ${devFilter} GROUP BY level`,
      today - 3, from).map(r => [r.level, r.n]));
    const levels = levelRows.map(r => ({ ...r, stopped: stopped.get(r.level) || 0 }));

    const byField = (name, field, extra = "") => all(`SELECT json_extract(e.data, '$.${field}') AS key, COUNT(*) AS n
      FROM events e JOIN devices d ON d.device = e.device WHERE e.day >= ? AND e.name = ? ${extra} ${devFilter}
      GROUP BY key ORDER BY n DESC LIMIT 30`, from, name);

    return {
      today: dateOf(today), days,
      totals: {
        installs: one(`SELECT COUNT(*) AS n FROM devices d WHERE 1 = 1 ${devFilter}`).n,
        playersToday: activeBy.get(today)?.n || 0,
        players7: one(`SELECT COUNT(DISTINCT a.device) AS n FROM active a JOIN devices d ON d.device = a.device WHERE a.day > ? ${devFilter}`, today - 7).n,
      },
      daily, cohorts, levels,
      purchases: all(`SELECT json_extract(e.data, '$.product') AS product, SUM(json_extract(e.data, '$.ok') = 1) AS ok,
          SUM(json_extract(e.data, '$.ok') = 0) AS failed
        FROM events e JOIN devices d ON d.device = e.device WHERE e.day >= ? AND e.name = 'purchase' ${devFilter}
        GROUP BY product ORDER BY ok DESC`, from),
      purchaseFailures: all(`SELECT json_extract(e.data, '$.product') AS product, COALESCE(json_extract(e.data, '$.reason'), '(older version)') AS reason,
          COUNT(*) AS n
        FROM events e JOIN devices d ON d.device = e.device WHERE e.day >= ? AND e.name = 'purchase' AND json_extract(e.data, '$.ok') = 0 ${devFilter}
        GROUP BY product, reason ORDER BY n DESC LIMIT 30`, from),
      ads: byField("ad", "placement", "AND json_extract(e.data, '$.completed') = 1"),
      boosters: byField("booster", "type"),
      offers: byField("offer", "offer", "AND json_extract(e.data, '$.action') = 'shown'"),
      rate: byField("rate", "answer"),
      stores: all(`SELECT COALESCE(NULLIF(d.store, ''), '?') AS store, COALESCE(NULLIF(d.version, ''), '?') AS version, COUNT(*) AS n
        FROM devices d WHERE d.last_day > ? ${devFilter} GROUP BY store, version ORDER BY n DESC LIMIT 20`, today - 7),
      events: all(`SELECT e.name, COUNT(*) AS n FROM events e JOIN devices d ON d.device = e.device WHERE e.day >= ? ${devFilter}
        GROUP BY e.name ORDER BY n DESC`, from),
    };
  }

  /** Deletes single events older than keepDays (the per-day player counts are kept). */
  function cleanup() { q.purge.run(rush.dayOf(now(), offset) - keepDays); }

  return { ingest, report, isAdmin, cleanup, enabled: !!adminKey };
}

/** "2026-12-02" for a day number (days since 2000-01-01). */
function dateOf(day) { return new Date((day + 10957) * 86400000).toISOString().slice(0, 10); }

module.exports = { createAnalytics, dateOf };
