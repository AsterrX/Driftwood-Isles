// Accounts for Driftwood Isles: a name, a password and up to three characters, so you can play on any computer.
// No email, no real names, nothing else. The password itself never gets here: the game stretches it first
// (PBKDF2), and only a salted hash of the result is kept.
import { DurableObject } from "cloudflare:workers";
import { note } from "./sort.js";

const NAME = /^[A-Za-z0-9._-]{3,16}$/;
const KEY = /^[0-9a-f]{64}$/;
const TOKEN = /^[0-9a-f]{64}$/;
const SLOTS = 3;
const MAX_SAVE = 512 * 1024;                 // characters in one saved angler (they're usually under 40,000)
const MAX_BODY = MAX_SAVE + 2048;
const MAX_TOKENS = 12;                       // computers signed in at the same time
const TOKEN_LIFE = 180 * 24 * 3600e3;        // since it was last used
const TRIES = 8, LOCKED = 15 * 60e3;
const ADMIN = "mr.pickle";                   // can only be made by whoever knows the ADMIN_HASH secret

const json = (body, status = 200) => Response.json(body, { status, headers: { "Cache-Control": "no-store" } });
const fail = (status, error, more) => json({ error, ...more }, status);

const hex = (buf) => [...new Uint8Array(buf)].map((b) => b.toString(16).padStart(2, "0")).join("");
const random = (bytes) => hex(crypto.getRandomValues(new Uint8Array(bytes)));
const sha = async (text) => hex(await crypto.subtle.digest("SHA-256", new TextEncoder().encode(text)));
/** Compares without giving away, by how long it takes, where the difference is. */
function same(a, b) {
  const x = new TextEncoder().encode(String(a)), y = new TextEncoder().encode(String(b));
  return x.byteLength === y.byteLength && crypto.subtle.timingSafeEqual(x, y);
}

export async function api(request, env, url) {
  const path = url.pathname.slice("/api".length), method = request.method;
  const ip = request.headers.get("CF-Connecting-IP") ?? "local";
  const account = (name) => env.ACCOUNTS.getByName(name.toLowerCase());
  const reply = ({ status, body }) => json(body, status);

  let body = {};
  if (method !== "GET") {
    if (Number(request.headers.get("Content-Length") ?? 0) > MAX_BODY) return fail(413, "big");
    const text = await request.text();
    if (text.length > MAX_BODY) return fail(413, "big");
    try { body = text ? JSON.parse(text) : {}; } catch { return fail(400, "json"); }
    if (typeof body !== "object" || body === null || Array.isArray(body)) return fail(400, "json");
  }

  if (method === "POST" && (path === "/join" || path === "/enter")) {
    const { name, key } = body;
    if (typeof name !== "string" || !NAME.test(name) || typeof key !== "string" || !KEY.test(key)) return fail(400, "name");
    const join = path === "/join";
    if (!(await env.GATE.getByName(ip).pass(join ? "join" : "enter"))) return fail(429, "slow");
    return reply(join ? await account(name).join(name, key) : await account(name).enter(name, key));
  }

  // feedback: anyone may send a note (a few an hour from one address)
  if (method === "POST" && path === "/feedback") {
    const n = note(body);
    if (!n) return fail(400, "text");
    if (!(await env.GATE.getByName(ip).pass("feedback"))) return fail(429, "slow");
    const id = await env.INBOX.getByName("inbox").add(n);
    return json({ id, kind: n.kind });
  }

  // everything else needs a token: "Bearer name:token"
  const who = (request.headers.get("Authorization") ?? "").match(/^Bearer ([A-Za-z0-9._-]{3,16}):([0-9a-f]{64})$/);
  if (!who || !TOKEN.test(who[2])) return fail(401, "token");
  const me = account(who[1]), token = who[2];
  if (method === "GET" && path === "/saves") return reply(await me.saves(token));
  const slot = path.match(/^\/saves\/([0-2])$/);
  if (slot && method === "PUT") {
    const { rev, data } = body;
    if (!Number.isInteger(rev) || rev < 0 || !(data === null || (typeof data === "string" && data.length <= MAX_SAVE && /^[A-Za-z0-9+/=]+$/.test(data)))) return fail(400, "save");
    return reply(await me.write(token, Number(slot[1]), rev, data));
  }
  if (method === "POST" && path === "/password") {
    if (typeof body.key !== "string" || !KEY.test(body.key) || typeof body.next !== "string" || !KEY.test(body.next)) return fail(400, "name");
    return reply(await me.password(token, body.key, body.next));
  }
  if (method === "POST" && path === "/leave") return reply(await me.leave(token));
  // reading feedback is for the admin only
  if (path === "/feedback" || path === "/feedback/done") {
    if (!(await me.isAdmin(token))) return fail(403, "admin");
    const inbox = env.INBOX.getByName("inbox");
    if (method === "GET") return json(await inbox.list());
    if (method === "POST" && Number.isInteger(body.id)) return json(await inbox.mark(body.id, body.done !== false));
    return fail(400, "id");
  }
  if (method === "DELETE" && path === "/account") return typeof body.key === "string" && KEY.test(body.key) ? reply(await me.remove(token, body.key)) : fail(400, "name");
  return fail(404, "path");
}

const ok = (body = {}) => ({ status: 200, body });
const no = (status, error, more) => ({ status, body: { error, ...more } });

/** One per name. Nothing is written until somebody really joins. */
export class Account extends DurableObject {
  get kv() { return this.ctx.storage.kv; }

  async token(a) {
    const t = random(32), now = Date.now();
    const id = await sha(t);
    const all = [...this.kv.list({ prefix: "token:" })].sort((x, y) => x[1] - y[1]);
    for (const [k, at] of all) if (now - at > TOKEN_LIFE) this.kv.delete(k);
    const left = all.filter(([, at]) => now - at <= TOKEN_LIFE);
    for (const [k] of left.slice(0, Math.max(0, left.length - MAX_TOKENS + 1))) this.kv.delete(k);
    this.kv.put("token:" + id, now);
    return ok({ name: a.name, token: t, admin: a.name.toLowerCase() === ADMIN });
  }

  /** The account, if this token may use it. */
  async open(token) {
    const id = "token:" + (await sha(token)), at = this.kv.get(id), now = Date.now();
    if (!at || now - at > TOKEN_LIFE) return null;
    if (now - at > 24 * 3600e3) this.kv.put(id, now);
    return this.kv.get("account") ?? null;
  }

  async isAdmin(token) {
    const a = await this.open(token);
    return Boolean(a && a.name.toLowerCase() === ADMIN);
  }

  async join(name, key) {
    if (this.kv.get("account")) return no(409, "taken");
    if (name.toLowerCase() === ADMIN && !(this.env.ADMIN_HASH && same(await sha(key), this.env.ADMIN_HASH))) return no(409, "taken");
    const salt = random(16), hash = await sha(salt + key);
    if (this.kv.get("account")) return no(409, "taken");        // someone was quicker while we were hashing
    const a = { name, salt, hash, at: Date.now(), fails: 0, until: 0 };
    this.kv.put("account", a);
    return this.token(a);
  }

  async enter(name, key) {
    let a = this.kv.get("account");
    if (!a) return name.toLowerCase() === ADMIN ? this.first(name, key) : no(401, "wrong");
    if (a.until > Date.now()) return no(429, "locked");
    const hash = await sha(a.salt + key);
    a = this.kv.get("account");
    if (!a) return no(401, "wrong");
    if (!same(hash, a.hash)) {
      a.fails++;
      if (a.fails >= TRIES) { a.fails = 0; a.until = Date.now() + LOCKED; }
      this.kv.put("account", a);
      return no(401, "wrong");
    }
    if (a.fails || a.until) { a.fails = 0; a.until = 0; this.kv.put("account", a); }
    return this.token(a);
  }

  /** The admin account doesn't have to be made first: the right password makes it. */
  async first(name, key) {
    const r = await this.join(name, key);
    return r.status === 200 ? r : no(401, "wrong");
  }

  async saves(token) {
    const a = await this.open(token);
    if (!a) return no(401, "token");
    const slots = [];
    for (let i = 0; i < SLOTS; i++) { const s = this.kv.get("save:" + i); slots.push(s ? { slot: i, rev: s.rev, at: s.at, data: s.data } : { slot: i, rev: 0, at: 0, data: null }); }
    return ok({ name: a.name, admin: a.name.toLowerCase() === ADMIN, slots });
  }

  /** rev is the version this save is based on. If another computer saved in between, it gets theirs back instead. */
  async write(token, slot, rev, data) {
    if (!(await this.open(token))) return no(401, "token");
    const s = this.kv.get("save:" + slot) ?? { rev: 0, at: 0, data: null };
    if (s.rev !== rev) return no(409, "newer", { rev: s.rev, at: s.at, data: s.data });
    this.kv.put("save:" + slot, { rev: rev + 1, at: Date.now(), data });
    return ok({ rev: rev + 1 });
  }

  async check(token, key) {
    const a = await this.open(token);
    if (!a) return { no: no(401, "token") };
    if (a.until > Date.now()) return { no: no(429, "locked") };
    if (same(await sha(a.salt + key), a.hash)) return { a };
    a.fails++;
    if (a.fails >= TRIES) { a.fails = 0; a.until = Date.now() + LOCKED; }
    this.kv.put("account", a);
    return { no: no(403, "wrong") };
  }

  async password(token, key, next) {
    const c = await this.check(token, key);
    if (c.no) return c.no;
    const salt = random(16), hash = await sha(salt + next);
    this.kv.put("account", { ...c.a, salt, hash, fails: 0, until: 0 });
    for (const [k] of [...this.kv.list({ prefix: "token:" })]) this.kv.delete(k);        // signs every other computer out
    return this.token(c.a);
  }

  async leave(token) {
    this.kv.delete("token:" + (await sha(token)));
    return ok();
  }

  async remove(token, key) {
    const c = await this.check(token, key);
    if (c.no) return c.no;
    await this.ctx.storage.deleteAll();
    return ok();
  }
}

/** Slows down whoever tries too much from one address. Forgets everything after a day. */
export class Gate extends DurableObject {
  async pass(what) {
    const [most, span] = what === "join" ? [10, 24 * 3600e3] : what === "feedback" ? [8, 3600e3] : [40, 10 * 60e3];
    const now = Date.now(), g = this.ctx.storage.kv.get(what);
    const n = g && now - g.from < span ? g : { from: now, n: 0 };
    if (n.n >= most) return false;
    n.n++;
    this.ctx.storage.kv.put(what, n);
    if (!(await this.ctx.storage.getAlarm())) await this.ctx.storage.setAlarm(now + 24 * 3600e3);
    return true;
  }
  async alarm() { await this.ctx.storage.deleteAll(); }
}
