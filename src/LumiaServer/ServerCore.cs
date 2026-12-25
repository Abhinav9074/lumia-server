using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

// Plain .NET (no Windows APIs) so that it can be tested on any computer.
// Public listener: status page and hosted sites. Admin listener (separate port,
// therefore a separate browser origin): login and file management.
namespace LumiaServer
{
    public sealed class ServerCore
    {
        private const long MaxUpload = 500L * 1024 * 1024;
        private const int MaxFailures = 5;
        private static readonly TimeSpan Lockout = TimeSpan.FromMinutes(15);
        private static readonly TimeSpan SessionLife = TimeSpan.FromHours(8);
        private static readonly TimeSpan Idle = TimeSpan.FromSeconds(30);

        private readonly string data, bundled, secretFile;
        private readonly Func<string> status;
        private readonly object gate = new object();
        private readonly Dictionary<string, DateTime> sessions = new Dictionary<string, DateTime>();
        private int failures, publicActive, adminActive;
        private DateTime lockedUntil;

        public ServerCore(string dataFolder, string bundledFolder, Func<string> statusText)
        {
            data = Path.GetFullPath(dataFolder);
            bundled = Path.GetFullPath(bundledFolder);
            secretFile = data + ".secret"; // beside the data folder, never inside it
            status = statusText;
            Directory.CreateDirectory(Path.Combine(data, "sites"));
            Directory.CreateDirectory(Path.Combine(data, "files"));
        }

        public bool HasPassword { get { return File.Exists(secretFile); } }

        // Called only from the phone's own screen. The password is shown once and only its hash is kept.
        public string NewPassword()
        {
            const string letters = "abcdefghjkmnpqrstuvwxyz23456789";
            var random = RandomBytes(20);
            var password = new string(random.Select(b => letters[b % letters.Length]).ToArray());
            var salt = Convert.ToBase64String(RandomBytes(16));
            File.WriteAllText(secretFile, salt + ":" + Hash(salt, password));
            lock (gate) { sessions.Clear(); failures = 0; lockedUntil = DateTime.MinValue; }
            return password;
        }

        private static byte[] RandomBytes(int count)
        {
            var bytes = new byte[count];
            using (var random = RandomNumberGenerator.Create()) random.GetBytes(bytes);
            return bytes;
        }

        private static string Hash(string salt, string password)
        {
            using (var sha = SHA256.Create())
                return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(salt + password)));
        }

        private sealed class Request
        {
            public string Method, Path, Query;
            public Dictionary<string, string> Headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            public string Header(string name) { string v; return Headers.TryGetValue(name, out v) ? v : ""; }
        }

        public async Task Handle(Stream input, Stream output, bool admin)
        {
            // Separate limits, so that heavy public traffic cannot lock the owner out.
            if (admin) { if (Interlocked.Increment(ref adminActive) > 8) { Interlocked.Decrement(ref adminActive); return; } }
            else if (Interlocked.Increment(ref publicActive) > 16) { Interlocked.Decrement(ref publicActive); return; }
            try
            {
                var request = await ReadRequest(input);
                if (request == null) return;
                if (admin) await Admin(request, input, output);
                else await Public(request, output);
                await output.FlushAsync();
            }
            catch (Exception)
            {
                // A bad or dropped client must not stop the server.
            }
            finally
            {
                if (admin) Interlocked.Decrement(ref adminActive);
                else Interlocked.Decrement(ref publicActive);
            }
        }

        private const int MaxRelayed = 8 * 1024 * 1024;

        // A request from the internet relay: "number\nMETHOD\npath". It only ever reaches the
        // public pages. The reply is the 4-byte number followed by an HTTP response.
        public async Task<byte[]> Relay(string message)
        {
            var parts = message.Split(new[] { '\n' }, 3);
            uint id;
            if (parts.Length != 3 || !uint.TryParse(parts[0], out id) || !parts[2].StartsWith("/")) return null;
            var target = parts[2].Split(new[] { '?' }, 2);
            var request = new Request { Method = parts[1], Path = target[0] };
            using (var reply = new LimitedStream(MaxRelayed))
            {
                reply.Write(new[] { (byte)(id >> 24), (byte)(id >> 16), (byte)(id >> 8), (byte)id }, 0, 4);
                try { await Public(request, reply); }
                catch (Exception)
                {
                    reply.SetLength(4);
                    reply.Position = 4;
                    await Text(reply, reply.Full ? "413 Payload Too Large" : "500 Internal Server Error",
                        reply.Full ? "File too large to serve over the internet" : "Error");
                }
                return reply.ToArray();
            }
        }

        private sealed class LimitedStream : MemoryStream
        {
            private readonly int limit;
            public bool Full;
            public LimitedStream(int limit) { this.limit = limit; }
            private void Check(int count)
            {
                Full = Position + count > limit;
                if (Full) throw new IOException("Too large");
            }
            public override void Write(byte[] buffer, int offset, int count) { Check(count); base.Write(buffer, offset, count); }
            public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken token)
            {
                Write(buffer, offset, count);
                return Task.CompletedTask;
            }
        }

        // Shared secret for the relay, kept beside (not inside) the downloadable data folder.
        public string RelayKey()
        {
            var file = data + ".relaykey";
            if (!File.Exists(file))
            {
                const string letters = "abcdefghjkmnpqrstuvwxyz23456789";
                File.WriteAllText(file, new string(RandomBytes(28).Select(b => letters[b % letters.Length]).ToArray()));
            }
            return File.ReadAllText(file);
        }

        private static async Task<int> Read(Stream input, byte[] buffer, int count)
        {
            var read = input.ReadAsync(buffer, 0, count);
            if (await Task.WhenAny(read, Task.Delay(Idle)) != read) throw new TimeoutException();
            return await read;
        }

        private static async Task<Request> ReadRequest(Stream input)
        {
            var one = new byte[1];
            var text = new StringBuilder();
            var deadline = DateTime.UtcNow + Idle;
            while (!(text.Length >= 4 && text[text.Length - 1] == '\n' && text[text.Length - 3] == '\n'))
            {
                if (text.Length > 16384 || DateTime.UtcNow > deadline || await Read(input, one, 1) == 0) return null;
                text.Append((char)one[0]);
            }
            var lines = text.ToString().Split(new[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries);
            var first = lines.Length > 0 ? lines[0].Split(' ') : new string[0];
            if (first.Length != 3) return null;
            var target = first[1].Split(new[] { '?' }, 2);
            var request = new Request { Method = first[0], Path = target[0], Query = target.Length > 1 ? target[1] : "" };
            foreach (var line in lines.Skip(1))
            {
                var colon = line.IndexOf(':');
                if (colon > 0) request.Headers[line.Substring(0, colon)] = line.Substring(colon + 1).Trim();
            }
            return request;
        }

        // Returns the full path for "a/b/c" under root, or null if it could leave the folder.
        public static string Resolve(string root, string relative)
        {
            var parts = relative.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var part in parts)
                if (part.EndsWith(".") || part.EndsWith(" ") || part.Any(c => c < 32 || "\\:*?\"<>|".IndexOf(c) >= 0))
                    return null;
            var full = parts.Aggregate(root, (a, b) => Path.Combine(a, b));
            return Path.GetFullPath(full).StartsWith(root, StringComparison.Ordinal) ? full : null;
        }

        private async Task Public(Request request, Stream output)
        {
            if (request.Method != "GET" && request.Method != "HEAD") { await Text(output, "405 Method Not Allowed", "Not allowed"); return; }
            var path = Uri.UnescapeDataString(request.Path);
            if (path == "/") { await Send(output, "200 OK", "text/html; charset=utf-8", status()); return; }

            string root = null, rest = null;
            var sites = Path.Combine(data, "sites");
            if (path == "/portfolio" || path.StartsWith("/portfolio/", StringComparison.Ordinal))
            {
                if (path == "/portfolio") { await Redirect(output, "/portfolio/"); return; }
                var replaced = Path.Combine(sites, "portfolio");
                root = File.Exists(Path.Combine(replaced, "index.html")) ? replaced : bundled;
                rest = path.Substring("/portfolio/".Length);
            }
            else if (path.StartsWith("/sites/", StringComparison.Ordinal))
            {
                var tail = path.Substring("/sites/".Length);
                var slash = tail.IndexOf('/');
                var name = slash < 0 ? tail : tail.Substring(0, slash);
                root = name.Length == 0 ? null : Resolve(sites, name);
                if (root != null && slash < 0 && Directory.Exists(root)) { await Redirect(output, request.Path + "/"); return; }
                rest = slash < 0 ? "" : tail.Substring(slash + 1);
            }

            var file = root == null ? null : Resolve(root, rest.Length == 0 || rest.EndsWith("/") ? rest + "index.html" : rest);
            if (file == null || !File.Exists(file)) { await Text(output, "404 Not Found", "Not found"); return; }
            await SendFile(output, file, ContentType(file), "", request.Method == "HEAD");
        }

        private async Task Admin(Request request, Stream input, Stream output)
        {
            if (request.Method == "GET" && request.Path == "/")
            {
                await Send(output, "200 OK", "text/html; charset=utf-8", AdminPage.Html);
                return;
            }
            // A custom header cannot be sent by another website without permission, which is never given.
            var changes = request.Method != "GET";
            if (changes && request.Header("X-Lumia") != "1") { await Text(output, "403 Forbidden", "Forbidden"); return; }

            long length;
            long.TryParse(request.Header("Content-Length"), out length);

            if (request.Method == "POST" && request.Path == "/login") { await Login(input, output, length); return; }
            var token = Cookie(request);
            if (!Valid(token)) { await Text(output, "401 Unauthorized", "Log in first"); return; }
            if (request.Method == "POST" && request.Path == "/logout")
            {
                lock (gate) sessions.Remove(token);
                await Text(output, "200 OK", "Logged out");
                return;
            }

            var relative = Uri.UnescapeDataString(request.Query.StartsWith("path=") ? request.Query.Substring(5) : "").Trim('/');
            var full = Resolve(data, relative);
            if (full == null) { await Text(output, "400 Bad Request", "Invalid path"); return; }
            // The two top folders must always exist.
            var protectedFolder = relative.Length == 0 || relative == "sites" || relative == "files";
            var inside = relative.StartsWith("sites/") || relative.StartsWith("files/");

            if (request.Method == "GET" && request.Path == "/list" && Directory.Exists(full))
            {
                var folder = new DirectoryInfo(full);
                var rows = folder.GetDirectories().OrderBy(d => d.Name).Select(d => "D\t0\t" + d.Name)
                    .Concat(folder.GetFiles().OrderBy(f => f.Name).Select(f => "F\t" + f.Length + "\t" + f.Name));
                await Text(output, "200 OK", string.Join("\n", rows));
            }
            else if (request.Method == "GET" && request.Path == "/download" && File.Exists(full))
            {
                // Always saved to disk, so an uploaded page can never run with admin rights.
                var name = Uri.EscapeDataString(Path.GetFileName(full));
                await SendFile(output, full, "application/octet-stream",
                    "Content-Disposition: attachment; filename*=UTF-8''" + name + "\r\n", false);
            }
            else if (request.Method == "PUT" && request.Path == "/upload" && inside)
            {
                if (!request.Headers.ContainsKey("Content-Length") || length < 0 || length > MaxUpload)
                {
                    await Text(output, "413 Payload Too Large", "Files up to 500 MB");
                    return;
                }
                await Save(input, full, length);
                await Text(output, "200 OK", "Saved");
            }
            else if (request.Method == "POST" && request.Path == "/folder" && inside)
            {
                Directory.CreateDirectory(full);
                await Text(output, "200 OK", "Created");
            }
            else if (request.Method == "DELETE" && request.Path == "/entry" && !protectedFolder)
            {
                if (Directory.Exists(full)) Directory.Delete(full, true);
                else File.Delete(full);
                await Text(output, "200 OK", "Deleted");
            }
            else await Text(output, "404 Not Found", "Not found");
        }

        private async Task Save(Stream input, string full, long length)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            var temporary = data + ".upload-" + Guid.NewGuid().ToString("N");
            try
            {
                using (var file = File.Create(temporary))
                {
                    var buffer = new byte[65536];
                    while (length > 0)
                    {
                        var read = await Read(input, buffer, (int)Math.Min(buffer.Length, length));
                        if (read == 0) throw new IOException("Upload cut short");
                        await file.WriteAsync(buffer, 0, read);
                        length -= read;
                    }
                }
                if (File.Exists(full)) File.Delete(full);
                File.Move(temporary, full);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }

        private async Task Login(Stream input, Stream output, long length)
        {
            if (length <= 0 || length > 200) { await Text(output, "400 Bad Request", "Bad request"); return; }
            var body = new byte[length];
            var got = 0;
            while (got < length)
            {
                var part = new byte[length - got];
                var read = await Read(input, part, part.Length);
                if (read == 0) return;
                Array.Copy(part, 0, body, got, read);
                got += read;
            }
            string token = null, code, message;
            lock (gate)
            {
                if (DateTime.UtcNow < lockedUntil) { code = "429 Too Many Requests"; message = "Locked. Try again in 15 minutes."; }
                else
                {
                    var saved = HasPassword ? File.ReadAllText(secretFile).Split(':') : null;
                    if (saved != null && SameText(Hash(saved[0], Encoding.UTF8.GetString(body)), saved[1]))
                    {
                        failures = 0;
                        token = Convert.ToBase64String(RandomBytes(32));
                        sessions[token] = DateTime.UtcNow + SessionLife;
                        code = "200 OK"; message = "Welcome";
                    }
                    else
                    {
                        if (++failures >= MaxFailures) { lockedUntil = DateTime.UtcNow + Lockout; failures = 0; }
                        code = "401 Unauthorized"; message = "Wrong password";
                    }
                }
            }
            var cookie = token == null ? "" : "Set-Cookie: session=" + token + "; HttpOnly; SameSite=Strict; Path=/\r\n";
            await Send(output, code, "text/plain; charset=utf-8", message, cookie);
        }

        private static bool SameText(string a, string b)
        {
            var difference = a.Length ^ b.Length;
            for (var i = 0; i < a.Length && i < b.Length; i++) difference |= a[i] ^ b[i];
            return difference == 0;
        }

        private static string Cookie(Request request)
        {
            var pair = request.Header("Cookie").Split(';').Select(c => c.Trim()).FirstOrDefault(c => c.StartsWith("session="));
            return pair == null ? "" : pair.Substring(8);
        }

        private bool Valid(string token)
        {
            lock (gate) { DateTime until; return sessions.TryGetValue(token, out until) && DateTime.UtcNow < until; }
        }

        private static string ContentType(string name)
        {
            switch (Path.GetExtension(name).ToLowerInvariant())
            {
                case ".html": case ".htm": return "text/html; charset=utf-8";
                case ".css": return "text/css; charset=utf-8";
                case ".js": case ".mjs": return "text/javascript; charset=utf-8";
                case ".json": return "application/json";
                case ".svg": return "image/svg+xml";
                case ".png": return "image/png";
                case ".jpg": case ".jpeg": return "image/jpeg";
                case ".gif": return "image/gif";
                case ".webp": return "image/webp";
                case ".ico": return "image/x-icon";
                case ".woff2": return "font/woff2";
                case ".wasm": return "application/wasm";
                case ".mp4": return "video/mp4";
                case ".mp3": return "audio/mpeg";
                case ".pdf": return "application/pdf";
                case ".txt": case ".md": return "text/plain; charset=utf-8";
                default: return "application/octet-stream";
            }
        }

        private static Task Head(Stream output, string code, string type, long length, string extra)
        {
            var head = Encoding.ASCII.GetBytes("HTTP/1.1 " + code + "\r\nContent-Type: " + type
                + "\r\nContent-Length: " + length + "\r\nConnection: close\r\nX-Content-Type-Options: nosniff"
                + "\r\nX-Frame-Options: DENY\r\nReferrer-Policy: no-referrer\r\nCache-Control: no-cache\r\n" + extra + "\r\n");
            return output.WriteAsync(head, 0, head.Length);
        }

        private static async Task Send(Stream output, string code, string type, string body, string extra = "")
        {
            var bytes = Encoding.UTF8.GetBytes(body);
            await Head(output, code, type, bytes.Length, extra);
            await output.WriteAsync(bytes, 0, bytes.Length);
        }

        private static Task Text(Stream output, string code, string body) { return Send(output, code, "text/plain; charset=utf-8", body); }

        private static Task Redirect(Stream output, string to) { return Head(output, "301 Moved Permanently", "text/plain", 0, "Location: " + to + "\r\n"); }

        private static async Task SendFile(Stream output, string path, string type, string extra, bool headOnly)
        {
            using (var file = File.OpenRead(path))
            {
                await Head(output, "200 OK", type, file.Length, extra);
                if (!headOnly) await file.CopyToAsync(output, 65536);
            }
        }
    }
}
