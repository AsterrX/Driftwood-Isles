using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Channels;

namespace Driftwood;

/// <summary>One connection to the relay (see the relay folder). Runs in the background; the game only looks at the queue.</summary>
public sealed class RelayLink
{
    /// <summary>Where friends meet. DI_RELAY points the tester, or your own relay, somewhere else.</summary>
    public const string Home = "wss://driftwood-relay.asterx.workers.dev";
    public static string Address => Environment.GetEnvironmentVariable("DI_RELAY") is { Length: > 0 } a ? a : Home;

    /// <summary>Goes up whenever the messages or the islands change, so only matching games can meet.</summary>
    public const string Protocol = "1";

    public const int Taken = 4001, Version = 4002, Full = 4003, NoRoom = 4004, TooMuch = 4008;
    // no letters or numbers that look alike (no I, L, O, 0 or 1)
    public const string Letters = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
    public const int CodeLength = 5;

    public static string NewCode() => RandomNumberGenerator.GetString(Letters, CodeLength);

    readonly ClientWebSocket ws = new();
    readonly CancellationTokenSource stop = new();
    readonly Channel<string> outbox = Channel.CreateUnbounded<string>();
    readonly Task running;

    public readonly ConcurrentQueue<string> Inbox = new();
    public volatile bool Open, Closed;
    public volatile int Reason;       // why the relay hung up, 0 = lost
    long heard = Environment.TickCount64;
    /// <summary>Seconds since anything at all came in.</summary>
    public float Silence => (Environment.TickCount64 - Interlocked.Read(ref heard)) / 1000f;

    public RelayLink(string code, string how, string key)
    {
        var uri = new Uri($"{Address.TrimEnd('/')}/room/{code}?how={how}&v={Protocol}&key={key}");
        ws.Options.KeepAliveInterval = TimeSpan.Zero;     // we send our own
        running = Task.Run(() => Run(uri));
    }

    public void Send(string text) { if (!Closed) outbox.Writer.TryWrite(text); }

    /// <summary>Says goodbye and hangs up. Quick, so the game can close straight after.</summary>
    public void Leave()
    {
        outbox.Writer.TryComplete();
        stop.CancelAfter(1500);
    }

    /// <summary>The same, but waits a moment so the goodbye gets out before the program ends.</summary>
    public void LeaveAndWait() { Leave(); try { running.Wait(700); } catch { } }

    public void Cut() => ws.Abort();

    async Task Run(Uri uri)
    {
        try
        {
            using (var slow = CancellationTokenSource.CreateLinkedTokenSource(stop.Token))
            {
                slow.CancelAfter(10000);
                await ws.ConnectAsync(uri, slow.Token);
            }
            Interlocked.Exchange(ref heard, Environment.TickCount64);
            Open = true;
            var sending = SendAll();
            await ReadAll();
            outbox.Writer.TryComplete();
            stop.CancelAfter(500);
            await sending;
        }
        catch { /* the game sees Closed and tries again */ }
        Open = false;
        Closed = true;
        ws.Dispose();
    }

    async Task SendAll()
    {
        try
        {
            await foreach (var text in outbox.Reader.ReadAllAsync(stop.Token))
                await ws.SendAsync(Encoding.UTF8.GetBytes(text), WebSocketMessageType.Text, true, stop.Token);
            if (ws.State == WebSocketState.Open) await ws.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "bye", stop.Token);
        }
        catch { ws.Abort(); }
    }

    async Task ReadAll()
    {
        var buf = new byte[16 * 1024];
        using var whole = new MemoryStream();
        while (true)
        {
            var r = await ws.ReceiveAsync(buf, stop.Token);
            if (r.MessageType == WebSocketMessageType.Close) { Reason = (int)(ws.CloseStatus ?? 0); return; }
            whole.Write(buf, 0, r.Count);
            if (whole.Length > 64 * 1024) return;
            if (!r.EndOfMessage) continue;
            Interlocked.Exchange(ref heard, Environment.TickCount64);
            string text = Encoding.UTF8.GetString(whole.GetBuffer(), 0, (int)whole.Length);
            whole.SetLength(0);
            if (text != "pong" && Inbox.Count < 2000) Inbox.Enqueue(text);
        }
    }
}
