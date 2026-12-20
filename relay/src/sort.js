// Sorting player feedback into kinds, and tidying a note before it is kept. Plain JS, so tests can use it too.
export const KINDS = ["bug", "balance", "idea", "looks", "other"];
const MIN_TEXT = 4, MAX_TEXT = 1000;

// what each kind sounds like (the game has the same list, in src/Game/Feedback.cs)
const WORDS = {
  bug: ["bug", "crash", "stuck", "broken", "glitch", "error", "freez", "frozen", "doesn't work", "does not work", "not working", "can't", "cannot", "won't", "fall through", "missing", "lag", "disappear", "wrong"],
  balance: ["chance", "luck", "odds", "too easy", "too hard", "too quick", "too fast", "too slow", "too rare", "too common", "rare", "overpowered", " op ", "expensive", "cheap", "price", "grind", "drop rate", "coins"],
  idea: ["add ", "would be cool", "would be nice", "suggest", "idea", "please make", "feature", "could you", "wish", "maybe", "new "],
  looks: ["look", "ugly", "pretty", "sprite", "animation", "animat", "sound", "music", "art", "colour", "color", "font", "menu", "weird"],
};

/** Picks the kind a note sounds most like; "other" if nothing fits. Earlier kinds win a tie. */
export function sort(text) {
  const t = " " + String(text).toLowerCase() + " ";
  let best = "other", most = 0;
  for (const kind of ["bug", "balance", "idea", "looks"]) {
    const n = WORDS[kind].filter((w) => t.includes(w)).length;
    if (n > most) { most = n; best = kind; }
  }
  return best;
}

const clip = (s, n) => (typeof s === "string" ? s : "").replace(/[\u0000-\u0008\u000b-\u001f\u007f]/g, "").slice(0, n);

/** Checks and tidies a note from the game, or returns null if it isn't one. */
export function note(body) {
  const text = clip(body.text, MAX_TEXT + 1).trim();
  if (text.length < MIN_TEXT || text.length > MAX_TEXT) return null;
  const kind = KINDS.includes(body.kind) ? body.kind : sort(text);
  return {
    text, kind,
    who: clip(body.who, 24), version: clip(body.version, 16), os: clip(body.os, 16), place: clip(body.place, 32),
    level: Number.isInteger(body.level) && body.level >= 0 && body.level < 10000 ? body.level : 0,
  };
}
