#!/bin/bash
# Two copies of the game play together. Needs a relay: cd relay && npm install && npm run dev
# Usage: tools/test_friends.sh PROGRAM OUTDIR   (DI_RELAY picks another relay)
set -u
GAME="$1"; OUT="$2"
export DI_RELAY="${DI_RELAY:-ws://127.0.0.1:8787}" DI_QUICK=6 DI_MEET="$OUT/meet"
rm -rf "$DI_MEET"; mkdir -p "$DI_MEET"
DI_ROLE=host "$GAME" --shots "$OUT/host" > "$OUT/host.log" 2>&1 &
H=$!
DI_ROLE=guest "$GAME" --shots "$OUT/guest" > "$OUT/guest.log" 2>&1 &
G=$!
wait $H; wait $G

# then four players, three of whom send nonsense
rm -rf "$DI_MEET"; mkdir -p "$DI_MEET"
node "$(dirname "$0")/../relay/test/noise.js" "$DI_RELAY" "$DI_MEET" > "$OUT/strangers.log" 2>&1 &
S=$!
DI_ROLE=noise "$GAME" --shots "$OUT/noise" > "$OUT/noise.log" 2>&1
wait $S
for r in host guest noise strangers; do echo "== $r"; grep -v "^shot" "$OUT/$r.log"; done
[ "$(grep -l "FRIENDS OK" "$OUT/host.log" "$OUT/guest.log" "$OUT/noise.log" | wc -l)" -eq 3 ] && ! grep -q FAIL "$OUT/strangers.log"
