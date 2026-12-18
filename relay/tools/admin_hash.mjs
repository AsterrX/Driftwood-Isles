// Prints the ADMIN_HASH secret for the admin account, without the password ever being written down.
//   node relay/tools/admin_hash.mjs
// Then: npx wrangler secret put ADMIN_HASH   (and paste what this printed)
// It does what the game does (src/Net/Account.cs, Stretch) and then what the server checks (accounts.js).
import { pbkdf2Sync, createHash } from "node:crypto";
import { createInterface } from "node:readline";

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
if (!name || !password) { console.error("Both are needed."); process.exit(1); }
const key = pbkdf2Sync(password, "driftwood-isles:" + name.toLowerCase(), 210000, 32, "sha256").toString("hex");
console.log("\nCopy this line, then run:  npx wrangler secret put ADMIN_HASH  and paste it.\n");
console.log(createHash("sha256").update(key).digest("hex"));
process.exit(0);
