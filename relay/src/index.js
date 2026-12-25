import { DurableObject } from "cloudflare:workers";

// Visitors reach this Worker over HTTPS. The phone keeps one outgoing WebSocket open
// to /_agent and answers each request. Only the phone's public pages are reachable.
const PASS = ["content-type", "location", "x-content-type-options", "x-frame-options", "referrer-policy", "cache-control"];

export default {
  fetch(request, env) {
    return env.RELAY.get(env.RELAY.idFromName("lumia")).fetch(request);
  },
};

async function sameText(a, b) {
  const enc = new TextEncoder();
  const [x, y] = await Promise.all([a, b].map((t) => crypto.subtle.digest("SHA-256", enc.encode(t))));
  return crypto.subtle.timingSafeEqual(x, y);
}

export class Relay extends DurableObject {
  constructor(ctx, env) {
    super(ctx, env);
    this.pending = new Map();
    this.next = 1;
    // Keep-alive replies are sent without waking the object.
    ctx.setWebSocketAutoResponse(new WebSocketRequestResponsePair("ping", "pong"));
  }

  async fetch(request) {
    const url = new URL(request.url);
    if (url.pathname === "/_agent") {
      const key = this.env.RELAY_KEY || "";
      const given = request.headers.get("Authorization") || "";
      if (key.length < 20 || !(await sameText(given, "Bearer " + key))) return new Response("Forbidden", { status: 403 });
      if (request.headers.get("Upgrade") !== "websocket") return new Response("Expected WebSocket", { status: 426 });
      for (const old of this.ctx.getWebSockets()) old.close(1012, "replaced");
      const [client, server] = Object.values(new WebSocketPair());
      this.ctx.acceptWebSocket(server);
      return new Response(null, { status: 101, webSocket: client });
    }

    if (request.method !== "GET" && request.method !== "HEAD") return new Response("Not allowed", { status: 405 });
    const phone = this.ctx.getWebSockets().at(-1);
    if (!phone) return new Response("The Lumia is offline right now.", { status: 503 });
    if (this.pending.size >= 32) return new Response("Busy, try again.", { status: 503 });
    const path = url.pathname + url.search;
    if (path.length > 2000) return new Response("Address too long", { status: 414 });

    const id = this.next++;
    const reply = new Promise((resolve) => {
      const timer = setTimeout(() => resolve(null), 25000);
      this.pending.set(id, (data) => { clearTimeout(timer); resolve(data); });
    });
    try {
      phone.send(id + "\n" + request.method + "\n" + path);
      const data = await reply;
      return data ? toResponse(data) : new Response("The Lumia did not answer in time.", { status: 504 });
    } catch {
      return new Response("Could not reach the Lumia.", { status: 502 });
    } finally {
      this.pending.delete(id);
    }
  }

  // Reply format: 4-byte request number, then an ordinary HTTP response.
  webSocketMessage(ws, message) {
    if (typeof message === "string" || message.byteLength < 4) return;
    const id = new DataView(message).getUint32(0);
    this.pending.get(id)?.(new Uint8Array(message, 4));
  }

  webSocketClose(ws) { try { ws.close(); } catch {} }
}

function toResponse(data) {
  let end = 0;
  while (end + 3 < data.length && !(data[end] === 13 && data[end + 1] === 10 && data[end + 2] === 13 && data[end + 3] === 10)) end++;
  const lines = new TextDecoder().decode(data.subarray(0, end)).split("\r\n");
  const status = Number(lines[0].split(" ")[1]) || 502;
  const headers = new Headers({ "Strict-Transport-Security": "max-age=31536000" });
  for (const line of lines.slice(1)) {
    const colon = line.indexOf(":");
    const name = line.slice(0, colon).toLowerCase();
    if (PASS.includes(name)) headers.set(name, line.slice(colon + 1).trim());
  }
  const body = data.slice(end + 4);
  return new Response(body.length ? body : null, { status, headers });
}
