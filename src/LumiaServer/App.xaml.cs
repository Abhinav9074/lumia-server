using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.ApplicationModel.Activation;
using Windows.Devices.Power;
using Windows.Networking;
using Windows.Networking.Connectivity;
using Windows.Networking.Sockets;
using Windows.Storage;
using Windows.Storage.Streams;
using Windows.System.Display;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace LumiaServer
{
    sealed partial class App : Application
    {
        private const string Port = "8080";
        private readonly DateTimeOffset started = DateTimeOffset.Now;
        private StreamSocketListener listener;
        private DisplayRequest display;
        private TextBlock status;
        private int requests;
        // Only files loaded here can be served, so a request can never reach other paths.
        private readonly Dictionary<string, byte[]> site = new Dictionary<string, byte[]>(StringComparer.Ordinal);

        public App()
        {
            InitializeComponent();
        }

        protected override async void OnLaunched(LaunchActivatedEventArgs args)
        {
            if (status != null)
            {
                Window.Current.Activate();
                return;
            }

            status = new TextBlock { Margin = new Thickness(24), FontSize = 20, TextWrapping = TextWrapping.Wrap };
            Window.Current.Content = status;
            Window.Current.Activate();

            // The app is suspended when the screen turns off, so keep the screen on.
            display = new DisplayRequest();
            display.RequestActive();

            try
            {
                await LoadSite();
                listener = new StreamSocketListener();
                listener.ConnectionReceived += OnConnection;
                await listener.BindServiceNameAsync(Port);
                status.Text = "Server running\n\nOpen on your Mac:\nhttp://" + LocalAddress() + ":" + Port + "/portfolio/"
                    + "\n\nStatus page: /\n\nKeep this app open.";
            }
            catch (Exception error)
            {
                status.Text = "Server failed to start:\n" + error.Message;
            }
        }

        private static string LocalAddress()
        {
            var host = NetworkInformation.GetHostNames()
                .FirstOrDefault(h => h.Type == HostNameType.Ipv4 && h.IPInformation != null);
            return host == null ? "<phone IP>" : host.CanonicalName;
        }

        private async void OnConnection(StreamSocketListener sender, StreamSocketListenerConnectionReceivedEventArgs args)
        {
            try
            {
                using (var socket = args.Socket)
                using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10)))
                {
                    var request = await ReadHeaders(socket.InputStream, timeout.Token);
                    var parts = request.Split(new[] { ' ', '\r' }, 3);
                    var path = parts.Length > 1 ? parts[1].Split('?')[0] : "/";
                    var count = Interlocked.Increment(ref requests);

                    var code = "200 OK";
                    var type = "text/html; charset=utf-8";
                    var extra = "";
                    byte[] body;
                    if (path == "/")
                    {
                        body = Encoding.UTF8.GetBytes(Page(count));
                    }
                    else if (path == "/portfolio")
                    {
                        // The trailing slash makes the page's relative links resolve.
                        code = "301 Moved Permanently";
                        extra = "Location: /portfolio/\r\n";
                        body = new byte[0];
                    }
                    else if (path.StartsWith("/portfolio/", StringComparison.Ordinal)
                        && site.TryGetValue(FileName(path), out body))
                    {
                        type = ContentType(FileName(path));
                    }
                    else
                    {
                        code = "404 Not Found";
                        body = Encoding.UTF8.GetBytes("Not found");
                    }

                    var head = Encoding.ASCII.GetBytes(
                        "HTTP/1.1 " + code + "\r\nContent-Type: " + type + "\r\n" + extra
                        + "Content-Length: " + body.Length + "\r\nConnection: close\r\n\r\n");
                    await socket.OutputStream.WriteAsync(head.AsBuffer());
                    await socket.OutputStream.WriteAsync(body.AsBuffer());
                    await socket.OutputStream.FlushAsync();
                }
            }
            catch (Exception)
            {
                // A dropped or slow client must not stop the server.
            }
        }

        private static async Task<string> ReadHeaders(IInputStream input, CancellationToken token)
        {
            var received = new StringBuilder();
            var buffer = new Windows.Storage.Streams.Buffer(1024);
            while (received.Length < 8192 && !received.ToString().Contains("\r\n\r\n"))
            {
                var read = await input.ReadAsync(buffer, buffer.Capacity, InputStreamOptions.Partial).AsTask(token);
                if (read.Length == 0) break;
                received.Append(Encoding.ASCII.GetString(read.ToArray()));
            }
            return received.ToString();
        }

        private async Task LoadSite()
        {
            var folder = await Windows.ApplicationModel.Package.Current.InstalledLocation.GetFolderAsync("Site");
            foreach (var file in await folder.GetFilesAsync())
            {
                site[file.Name] = (await FileIO.ReadBufferAsync(file)).ToArray();
            }
        }

        private static string FileName(string path)
        {
            var name = path.Substring("/portfolio/".Length);
            return name.Length == 0 ? "index.html" : name;
        }

        private static string ContentType(string name)
        {
            if (name.EndsWith(".html")) return "text/html; charset=utf-8";
            if (name.EndsWith(".css")) return "text/css; charset=utf-8";
            if (name.EndsWith(".js")) return "text/javascript; charset=utf-8";
            if (name.EndsWith(".woff2")) return "font/woff2";
            return "text/plain; charset=utf-8";
        }

        private string Page(int count)
        {
            var report = Battery.AggregateBattery.GetReport();
            var full = report.FullChargeCapacityInMilliwattHours;
            var left = report.RemainingCapacityInMilliwattHours;
            var battery = full > 0 && left != null ? (100 * left.Value / full.Value) + "%" : "unknown";
            var up = DateTimeOffset.Now - started;
            return "<!doctype html><meta name=viewport content='width=device-width'><title>Lumia Server</title>"
                + "<body style='font-family:sans-serif;margin:2em'><h1>Hello from the Lumia 830</h1>"
                + "<p>Uptime: " + (int)up.TotalHours + "h " + up.Minutes + "m</p>"
                + "<p>Battery: " + battery + " (" + report.Status + ")</p>"
                + "<p>Requests served: " + count + "</p>";
        }
    }
}
