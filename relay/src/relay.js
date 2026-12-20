// The Driftwood Isles relay: passes messages between friends who share a room code.
// Rooms keep no names and no history, and exist only while someone is in them. Accounts are in accounts.js.
import { DurableObject } from "cloudflare:workers";
import { api } from "./accounts.js";
export { Account, Gate } from "./accounts.js";
export { Inbox } from "./feedback.js";

const MAX_PLAYERS = 4;
const MAX_SIZE = 8192;      // characters in one message
const MAX_RATE = 40;        // messages a second from one player (the game sends about 10)

// reasons for closing, understood by the game (src/Net/Relay.cs)
const TAKEN = 4001, VERSION = 4002, FULL = 4003, NO_ROOM = 4004, TOO_MUCH = 4008;

export default {
  async fetch(request, env) {
    const url = new URL(request.url);
    if (url.pathname.startsWith("/api/")) return api(request, env, url);
    const room = url.pathname.match(/^\/room\/([A-HJ-NP-Z2-9]{5})$/);
    if (!room) return new Response("Driftwood Isles relay\n");
    if (request.headers.get("Upgrade") !== "websocket") return new Response("Expected a WebSocket\n", { status: 426 });
    return env.ROOMS.getByName(room[1]).fetch(request);
  },
};

export class Room extends DurableObject {
  constructor(ctx, env) {
    super(ctx, env);
    this.rates = new Map();
    this.ctx.setWebSocketAutoResponse(new WebSocketRequestResponsePair("ping", "pong"));
  }

  /** Everyone in the room right now: [socket, { id, v, key }]. */
  players() {
    return this.ctx.getWebSockets()
      .filter((ws) => ws.readyState === WebSocket.OPEN)
      .map((ws) => [ws, ws.deserializeAttachment()])
      .filter(([, who]) => who && !who.gone);
  }

  async fetch(request) {
    const q = new URL(request.url).searchParams;
    const how = q.get("how"), v = (q.get("v") ?? "").slice(0, 16), key = (q.get("key") ?? "").slice(0, 40);
    const [client, server] = Object.values(new WebSocketPair());

    // someone coming back after losing the connection takes their own place again
    for (const [ws, who] of this.players())
      if (key && who.key === key) this.leave(ws, who, 1000, "replaced");

    const here = this.players();
    const no = how === "host" && here.length ? TAKEN
      : how === "join" && !here.length ? NO_ROOM
      : here.length && here[0][1].v !== v ? VERSION
      : here.length >= MAX_PLAYERS ? FULL : 0;
    if (no) {
      server.accept();
      server.close(no, "no");
      return new Response(null, { status: 101, webSocket: client });
    }

    // ids only go up, so the lowest one in a room is always whoever has been there longest: the host
    const id = Math.max(0, ...here.map(([, who]) => who.id)) + 1;
    this.ctx.acceptWebSocket(server);
    server.serializeAttachment({ id, v, key });
    this.send(server, "!" + JSON.stringify({ you: id, all: here.map(([, who]) => who.id) }));
    for (const [ws] of here) this.send(ws, "!" + JSON.stringify({ in: id }));
    return new Response(null, { status: 101, webSocket: client });
  }

  webSocketMessage(from, message) {
    const who = from.deserializeAttachment();
    if (!who || who.gone) return;
    const now = Date.now(), rate = this.rates.get(who.id) ?? { at: now, n: 0 };
    if (now - rate.at > 1000) { rate.at = now; rate.n = 0; }
    rate.n++;
    this.rates.set(who.id, rate);
    if (typeof message !== "string" || message.length > MAX_SIZE || rate.n > MAX_RATE) return this.leave(from, who, TOO_MUCH, "too much");
    for (const [ws] of this.players()) if (ws !== from) this.send(ws, who.id + ":" + message);
  }

  webSocketClose(ws) { this.leave(ws, ws.deserializeAttachment(), 1000, "bye"); }
  webSocketError(ws) { this.leave(ws, ws.deserializeAttachment(), 1011, "error"); }

  leave(ws, who, code, why) {
    if (who && !who.gone) {
      ws.serializeAttachment({ ...who, gone: true });
      this.rates.delete(who.id);
      for (const [other] of this.players()) if (other !== ws) this.send(other, "!" + JSON.stringify({ out: who.id }));
    }
    try { ws.close(code, why); } catch { /* already closed */ }
  }

  send(ws, text) {
    try { ws.send(text); } catch { /* it's closing; webSocketClose tells the others */ }
  }
}
