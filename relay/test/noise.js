// Three players who send nonsense, for the game's own test: tools/test_friends.sh
// Usage: node noise.js RELAY MEETFOLDER
import { existsSync, readFileSync } from "node:fs";
const [, , relay, meet] = process.argv, wait = (ms) => new Promise((r) => setTimeout(r, ms));
const until = async (f) => { for (let i = 0; i < 600 && !existsSync(`${meet}/${f}`); i++) await wait(100); };
await until("code");
const code = readFileSync(`${meet}/code`, "utf8"), pick = (a) => a[Math.floor(Math.random() * a.length)];
const v = process.env.DI_VERSION ?? "3";
const join = () => new Promise((ok) => {
  const ws = new WebSocket(`${relay}/room/${code}?how=join&v=${encodeURIComponent(v)}&key=${Math.random()}`);
  ws.onopen = () => setTimeout(() => ok(ws), 200);
  ws.onclose = (e) => { ws.why = e.code; ok(ws); };
});
const all = [];
for (let i = 0; i < 3; i++) {
  const ws = await join(); all.push(ws);
  if (ws.why) console.log("could not join:", ws.why);
  ws.send(`h|{"Name":"${["Maple", "Ash", "Juniper"][i]}","Level":${i * 7 + 2},"Look":{"Hat":"${["none", "straw", "cap"][i]}","Hair":"long","Shirt":"${["f0c040", "60c080", "b070e0"][i]}"}}`);
  let n = 0; ws.t = setInterval(() => ws.send(`s|${(n++ * 0.1).toFixed(3)}|${1552 + (i - 1) * 34}|${1834 + (i % 2) * 8}|0|0|0|0|0|0|rowboat|idle|0|0|0|0|0|rod:willow|0`), 100);
}
const fifth = await join();
await wait(500);
console.log(fifth.why === 4003 ? "PASS a fifth player is told the room is full" : "FAIL a fifth player: " + fifth.why);
await until("go");
for (const ws of all) clearInterval(ws.t);
const bits = ["", "NaN", "-1", "1e39", "999999999999999999999", "Infinity", "-Infinity", "0.5", "12", "\u{1F41F}", "null", "{}", "rod:", "rod:nope", "fish:nope:1:x", "fish:manta_ray:NaN:", "fish:manta_ray:1e30:Shiny", "fish", "reel", "cast", "wait", "bite", "charge", "rain", "willow", "manta_ray", "laugh", "wow", "0,0,0", "3,NaN,1e39,9", "-5,1,1,1", "4"];
const hellos = ["h|", "h|null", "h|[]", "h|{", 'h|{"Name":null,"Look":null,"Records":null}', 'h|{"Name":"<b>%s{0}\\u0000\\n\u{1F41F}AAAAAAAAAAAAAAAAAAAAAAAAAAAAA","Level":-99999,"BestFish":"nope","BestKg":1e30,"Look":{"Hat":"nope","Hair":"nope","HairColor":"zzzzzz","Shirt":""},"Records":{"":1}}'];
const end = Date.now() + 11000;
while (Date.now() < end) {
  for (const ws of all) {
    if (ws.readyState !== 1) continue;
    const lines = [];
    for (let i = 0; i < 12; i++) lines.push(Math.random() < 0.15 ? pick(hellos) : [pick([..."seebfckdDrRwWnzqBBHHV!", ""]), ...Array.from({ length: Math.floor(Math.random() * 20) }, () => pick(bits))].join("|"));
    ws.send(lines.join("\n"));
  }
  await wait(60);
}
console.log("noise done", all.map((ws) => ws.why ?? "still in").join(", "));
process.exit(0);
