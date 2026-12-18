// Prints the ADMIN_HASH secret for the admin account, without the password ever being written down.
//   node relay/tools/admin_hash.mjs
// Then: npx wrangler secret put ADMIN_HASH   (and paste what this printed)
// It does what the game does (src/Net/Account.cs, Stretch) and then what the server checks (accounts.js).
import { pbkdf2Sync, createHash } from "node:crypto";
import { createInterface } from "node:readline";

const tty = Boolean(process.stdin.isTTY);
const rl = createInterface({ input: process.stdin, output: process.stdout, terminal: tty });
let hiding = false;
const write = rl._writeToOutput.bind(rl);
rl._writeToOutput = (s) => { if (!hiding) write(s); };   // typed characters of the password aren't shown
const lines = rl[Symbol.asyncIterator]();
async function ask(question, hidden) {
  process.stdout.write(question);
  hiding = hidden;
  const { value = "" } = await lines.next();
  hiding = false;
  if (hidden && tty) process.stdout.write("\n");
  return value;
}

const name = (await ask("Admin name: ", false)).trim();
const password = await ask("Admin password (hidden): ", true);
rl.close();
if (!name || !password) { console.error("Both are needed."); process.exit(1); }
const key = pbkdf2Sync(password, "driftwood-isles:" + name.toLowerCase(), 210000, 32, "sha256").toString("hex");
console.log(createHash("sha256").update(key).digest("hex"));
