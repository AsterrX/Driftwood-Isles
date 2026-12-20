// Run "npm run dev" first, with a .dev.vars whose ADMIN_HASH belongs to the password "test-admin-pw".
import { pbkdf2Sync } from "node:crypto";
import { sort } from "../src/sort.js";
const home = process.env.RELAY_HTTP ?? "http://127.0.0.1:8787";
const ip = "10.1.0." + Date.now() % 250 + Math.random();
let bad = 0;
const check = (ok, what) => { console.log((ok ? "  ok   " : "  FAIL ") + what); if (!ok) bad++; };
const stretch = (name, pw) => pbkdf2Sync(pw, "driftwood-isles:" + name.toLowerCase(), 210000, 32, "sha256").toString("hex");
const ask = async (method, path, body, me) => {
  const r = await fetch(home + "/api" + path, { method, body: body === undefined ? undefined : JSON.stringify(body), headers: { "CF-Connecting-IP": ip, ...(me ? { Authorization: `Bearer ${me.name}:${me.token}` } : {}) } });
  return { status: r.status, ...(await r.json()) };
};

check(sort("the game crashed when I opened the bag") === "bug", "a crash is a bug");
check(sort("I got stuck on the mountain") === "bug", "stuck is a bug");
check(sort("the stormbringer rod comes too quickly, the chance is too high") === "balance", "chances are balance");
check(sort("you should add a pet dog, would be cool") === "idea", "an idea");
check(sort("the rod animation looks weird") === "looks", "looks");
check(sort("hello there friends") === "other", "anything else");

const stamp = "note " + Date.now();
let r = await ask("POST", "/feedback", { text: stamp + " the game crashed on the boat", who: "tester", version: "3.2.0", os: "mac", place: "Homeport", level: 7 });
check(r.status === 200 && r.kind === "bug", "anyone can send a note, and it gets sorted");
r = await ask("POST", "/feedback", { text: stamp + " pick a kind myself", kind: "idea" });
check(r.status === 200 && r.kind === "idea", "or the player picks the kind");
check((await ask("POST", "/feedback", { text: "x" })).status === 400, "too short");
check((await ask("POST", "/feedback", { text: "y".repeat(1001) })).status === 400, "too long");
check((await ask("POST", "/feedback", { text: 5 })).status === 400, "not text");
check((await ask("GET", "/feedback")).status === 401, "nobody can read them without signing in");

const name = "F" + Date.now().toString(36);
const someone = await ask("POST", "/join", { name, key: stretch(name, "hunter22") });
check((await ask("GET", "/feedback", undefined, someone)).status === 403, "an ordinary player can't read them");
check((await ask("POST", "/feedback/done", { id: 1 }, someone)).status === 403, "or tick them off");

const admin = await ask("POST", "/enter", { name: "Mr.Pickle", key: stretch("mr.pickle", "test-admin-pw") });
r = await ask("GET", "/feedback", undefined, admin);
const mine = (r.notes ?? []).filter((n) => n.text.startsWith(stamp));
check(r.status === 200 && mine.length === 2, "the admin reads them");
const crash = mine.find((n) => n.kind === "bug");
check(crash && crash.version === "3.2.0" && crash.place === "Homeport" && crash.level === 7 && crash.who === "tester", "with where it came from");
check(r.counts.bug >= 1 && r.counts.idea >= 1, "and how many of each");
check((await ask("POST", "/feedback/done", { id: crash.id }, admin)).status === 200, "the admin ticks one off");
r = await ask("GET", "/feedback", undefined, admin);
check(r.notes.find((n) => n.id === crash.id).done === 1, "and it stays ticked");

let slowed = false;
for (let i = 0; i < 10 && !slowed; i++) slowed = (await ask("POST", "/feedback", { text: "spam spam " + i })).status === 429;
check(slowed, "one address can't flood the inbox");
console.log(bad ? `${bad} FAILED` : "feedback OK");
process.exit(bad ? 1 : 0);
