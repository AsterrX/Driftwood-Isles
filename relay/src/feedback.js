// Player feedback for Driftwood Isles: anyone can send a note from the pause menu, and only the admin can read them.
// The game sorts each note into a kind as the player types (they can change it); if it doesn't, the same rules run here.
import { DurableObject } from "cloudflare:workers";
import { KINDS } from "./sort.js";
const KEEP = 3000;

/** There's just one: every note in one place, newest kept, the oldest forgotten past KEEP. */
export class Inbox extends DurableObject {
  constructor(ctx, env) {
    super(ctx, env);
    ctx.blockConcurrencyWhile(async () => {
      this.ctx.storage.sql.exec(`CREATE TABLE IF NOT EXISTS notes (
        id INTEGER PRIMARY KEY AUTOINCREMENT, at INTEGER NOT NULL, kind TEXT NOT NULL, text TEXT NOT NULL,
        who TEXT, version TEXT, os TEXT, place TEXT, level INTEGER, done INTEGER NOT NULL DEFAULT 0)`);
    });
  }

  add(n) {
    const sql = this.ctx.storage.sql;
    const id = sql.exec("INSERT INTO notes (at, kind, text, who, version, os, place, level) VALUES (?, ?, ?, ?, ?, ?, ?, ?) RETURNING id",
      Date.now(), n.kind, n.text, n.who, n.version, n.os, n.place, n.level).one().id;
    sql.exec("DELETE FROM notes WHERE id <= ?", id - KEEP);
    return id;
  }

  /** Open notes first, newest first; then the ones marked done. */
  list(limit = 400) {
    const sql = this.ctx.storage.sql;
    const notes = sql.exec("SELECT * FROM notes ORDER BY done ASC, id DESC LIMIT ?", limit).toArray();
    const counts = Object.fromEntries(KINDS.map((k) => [k, 0]));
    for (const row of sql.exec("SELECT kind, COUNT(*) AS n FROM notes WHERE done = 0 GROUP BY kind").toArray()) counts[row.kind] = row.n;
    return { notes, counts };
  }

  mark(id, done) {
    this.ctx.storage.sql.exec("UPDATE notes SET done = ? WHERE id = ?", done ? 1 : 0, id);
    return {};
  }
}
