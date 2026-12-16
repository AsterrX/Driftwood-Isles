// Run "npm run dev" in another terminal first. Checks the rules of a room against a running relay.
const BASE = process.env.RELAY ?? "ws://127.0.0.1:8787";
const CODE = () => Array.from({ length: 5 }, () => "ABCDEFGHJKMNPQRSTUVWXYZ23456789"[Math.floor(Math.random() * 31)]).join("");
const wait = (ms) => new Promise((r) => setTimeout(r, ms));
let bad = 0;
const check = (ok, what) => { console.log((ok ? "  PASS " : "  FAIL ") + what); if (!ok) bad++; };

async function enter(code, how, { v = "1", key = crypto.randomUUID() } = {}) {
  const ws = new WebSocket(`${BASE}/room/${code}?how=${how}&v=${v}&key=${key}`);
  const p = { ws, got: [], closed: 0, key };
  ws.onmessage = (e) => p.got.push(e.data);
  ws.onclose = (e) => { p.closed = e.code; };
  ws.onerror = () => {};
  await wait(process.env.RELAY ? 1200 : 350);   // the real internet is slower
  p.me = p.got[0]?.startsWith("!") ? JSON.parse(p.got[0].slice(1)).you : 0;
  return p;
}

const c = CODE();
check((await enter(c, "join")).closed === 4004, "joining a room that isn't there is refused");
const a = await enter(c, "host");
check(a.me === 1, "a room can be opened");
check((await enter(c, "host")).closed === 4001, "a code in use can't be opened twice");
check((await enter(c, "join", { v: "2" })).closed === 4002, "a different version is refused");
const b = await enter(c, "join");
check(b.me === 2 && a.got.at(-1) === '!{"in":2}', "a friend joins and the host hears about it");
a.ws.send("s|1\ne|wave"); await wait(400);
check(b.got.at(-1) === "1:s|1\ne|wave" && a.got.length === 2, "messages reach the others, marked with who sent them");
b.ws.send("ping"); await wait(400);
check(b.got.at(-1) === "pong" && a.got.length === 2, "pings are answered without bothering anyone");
const d = await enter(c, "join"), e = await enter(c, "join");
check((await enter(c, "join")).closed === 4003, "a fifth player is refused");
const d2 = await enter(c, "back", { key: d.key });
check(d2.me === 5 && d.ws.readyState > 1, "someone who lost the connection gets their place back");
e.ws.close(); await wait(400);
check(a.got.at(-1) === '!{"out":4}', "leaving tells the others");
a.ws.close(); await wait(400);
check(b.got.at(-1) === '!{"out":1}', "the room goes on when the host leaves");
for (let i = 0; i < 60; i++) b.ws.send("x"); await wait(300);
check(b.closed === 4008, "flooding gets you thrown out");
d2.ws.close(); await wait(300);
check((await enter(c, "join")).closed === 4004, "the room is gone when the last one leaves");
console.log(bad ? `${bad} FAILURES` : "RELAY OK");
process.exit(bad ? 1 : 0);
