// Reads the feedback players sent from the game, sorted by kind. Only the admin account can.
//   node relay/tools/feedback.mjs            open notes, grouped by kind
//   node relay/tools/feedback.mjs all        the ticked-off ones too
//   node relay/tools/feedback.mjs done 12    tick off note 12
// RELAY_HTTP=http://127.0.0.1:8787 reads a local test relay instead.
import { pbkdf2Sync } from "node:crypto";
import { createInterface } from "node:readline";

const home = process.env.RELAY_HTTP ?? "https://driftwood-relay.asterx.workers.dev";
const tty = Boolean(process.stdin.isTTY);
const piped = tty ? null : createInterface({ input: process.stdin })[Symbol.asyncIterator]();

/** Reads one typed line. With `stars`, each letter shows as * instead. */
function ask(question, stars) {
  process.stdout.write(question);
  if (!tty) {   // piped in: just take the next line
    return piped.next().then((r) => r.value ?? "");
  }
  return new Promise((done) => {
    let text = "";
    process.stdin.setRawMode(true);
    process.stdin.resume();
    process.stdin.setEncoding("utf8");
    const onData = (chunk) => {
      for (const ch of chunk) {
        if (ch === "\r" || ch === "\n") {
          process.stdin.setRawMode(false); process.stdin.pause(); process.stdin.off("data", onData);
          process.stdout.write("\n"); done(text); return;
        }
        if (ch === "\u0003") { process.stdout.write("\n"); process.exit(1); }          // Ctrl+C
        if (ch === "\u007f" || ch === "\b") {                                            // Backspace
          if (text.length) { text = text.slice(0, -1); process.stdout.write("\b \b"); }
          continue;
        }
        if (ch < " ") continue;
        text += ch; process.stdout.write(stars ? "*" : ch);
      }
    };
    process.stdin.on("data", onData);
  });
}

const name = (await ask("Admin name: ", false)).trim();
const password = await ask("Admin password: ", true);
const key = pbkdf2Sync(password, "driftwood-isles:" + name.toLowerCase(), 210000, 32, "sha256").toString("hex");
const call = async (method, path, body, me) => {
  const r = await fetch(home + "/api" + path, { method, body: body && JSON.stringify(body),
    headers: me ? { Authorization: `Bearer ${me.name}:${me.token}` } : {} });
  return { status: r.status, ...(await r.json().catch(() => ({}))) };
};
const me = await call("POST", "/enter", { name, key });
if (me.status !== 200) { console.error("Couldn't sign in (" + (me.error ?? me.status) + ")."); process.exit(1); }

const [what, id] = process.argv.slice(2);
if (what === "done") {
  const r = await call("POST", "/feedback/done", { id: Number(id) }, me);
  console.log(r.status === 200 ? `Ticked off #${id}.` : "Couldn't: " + (r.error ?? r.status));
} else {
  const r = await call("GET", "/feedback", undefined, me);
  if (r.status !== 200) { console.error("Couldn't read it: " + (r.error ?? r.status)); process.exit(1); }
  const names = { bug: "BUGS", balance: "BALANCE", idea: "IDEAS", looks: "LOOKS & SOUND", other: "OTHER" };
  for (const kind of Object.keys(names)) {
    const notes = r.notes.filter((n) => n.kind === kind && (what === "all" || !n.done));
    if (!notes.length) continue;
    console.log(`\n== ${names[kind]} (${r.counts[kind]} open) ==`);
    for (const n of notes) {
      const when = new Date(n.at).toLocaleString();
      console.log(`#${n.id}${n.done ? " (done)" : ""}  ${when}  ${n.who || "anon"}  v${n.version || "?"} ${n.os}  ${n.place}  lv${n.level}`);
      console.log("   " + n.text.replace(/\n/g, "\n   "));
    }
  }
  if (!r.notes.some((n) => what === "all" || !n.done)) console.log("No new feedback.");
}
await call("POST", "/leave", {}, me);
process.exit(0);
