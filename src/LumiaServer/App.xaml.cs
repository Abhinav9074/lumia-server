using System;
using System.IO;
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
using Windows.Storage.Streams;
using UnicodeEncoding = Windows.Storage.Streams.UnicodeEncoding;
using Windows.Storage;
using Windows.System.Display;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace LumiaServer
{
    sealed partial class App : Application
    {
        private readonly DateTimeOffset started = DateTimeOffset.Now;
        private StreamSocketListener sites, admin;
        private DisplayRequest display;
        private ServerCore server;
        private TextBlock status, internet;
        private const string PublicAddress = "lumia.zitller.workers.dev";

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
            var reset = new Button { Content = "New admin password", Margin = new Thickness(24) };
            var panel = new StackPanel();
            internet = new TextBlock { Margin = new Thickness(24, 0, 24, 0), FontSize = 20, TextWrapping = TextWrapping.Wrap };
            var showKey = new Button { Content = "Show relay key", Margin = new Thickness(24, 24, 24, 0) };
            panel.Children.Add(status);
            panel.Children.Add(internet);
            panel.Children.Add(showKey);
            panel.Children.Add(reset);
            Window.Current.Content = panel;
            Window.Current.Activate();

            // The app is suspended when the screen turns off, so keep the screen on.
            display = new DisplayRequest();
            display.RequestActive();

            try
            {
                server = new ServerCore(
                    Path.Combine(ApplicationData.Current.LocalFolder.Path, "data"),
                    Path.Combine(Windows.ApplicationModel.Package.Current.InstalledLocation.Path, "Site"),
                    StatusPage);
                sites = await Listen("8080", false);
                admin = await Listen("8081", true);
                var address = "http://" + LocalAddress();
                var info = "Server running\n\nWebsites:\n" + address + ":8080/portfolio/\n\nAdmin:\n" + address + ":8081";
                status.Text = info;
                if (!server.HasPassword)
                    status.Text = info + "\n\nAdmin password (write it down now):\n" + server.NewPassword();
                showKey.Click += (s, e) => showKey.Content = server.RelayKey();
                KeepRelayConnected();
                reset.Click += (s, e) => status.Text = info + "\n\nAdmin password (write it down now):\n" + server.NewPassword();
            }
            catch (Exception error)
            {
                status.Text = "Server failed to start:\n" + error.Message;
            }
        }

        private async Task<StreamSocketListener> Listen(string port, bool isAdmin)
        {
            var listener = new StreamSocketListener();
            listener.ConnectionReceived += async (s, e) =>
            {
                using (var socket = e.Socket)
                {
                    await server.Handle(socket.InputStream.AsStreamForRead(0), socket.OutputStream.AsStreamForWrite(), isAdmin);
                }
            };
            await listener.BindServiceNameAsync(port);
            return listener;
        }

        // Keeps one outgoing connection to the relay, reconnecting whenever it drops.
        private async void KeepRelayConnected()
        {
            while (true)
            {
                MessageWebSocket socket = null;
                try
                {
                    var closed = false;
                    var lastReply = DateTime.UtcNow;
                    var sending = new SemaphoreSlim(1);
                    socket = new MessageWebSocket();
                    socket.Control.MessageType = SocketMessageType.Utf8;
                    socket.SetRequestHeader("Authorization", "Bearer " + server.RelayKey());
                    socket.Closed += (s, e) => closed = true;
                    socket.MessageReceived += async (s, e) =>
                    {
                        try
                        {
                            string message;
                            using (var reader = e.GetDataReader())
                            {
                                reader.UnicodeEncoding = UnicodeEncoding.Utf8;
                                message = reader.ReadString(reader.UnconsumedBufferLength);
                            }
                            lastReply = DateTime.UtcNow;
                            if (message == "pong") return;
                            var reply = await server.Relay(message);
                            if (reply != null) await Send(s, sending, SocketMessageType.Binary, reply);
                        }
                        catch (Exception) { closed = true; }
                    };
                    await socket.ConnectAsync(new Uri("wss://" + PublicAddress + "/_agent"));
                    internet.Text = "\nInternet: connected\nhttps://" + PublicAddress + "/portfolio/";
                    while (!closed && DateTime.UtcNow - lastReply < TimeSpan.FromMinutes(3))
                    {
                        await Send(socket, sending, SocketMessageType.Utf8, Encoding.UTF8.GetBytes("ping"));
                        await Task.Delay(TimeSpan.FromSeconds(45));
                    }
                }
                catch (Exception)
                {
                    // Offline, relay not set up yet, or key not accepted: try again shortly.
                }
                if (socket != null) socket.Dispose();
                internet.Text = "\nInternet: not connected (retrying)";
                await Task.Delay(TimeSpan.FromSeconds(15));
            }
        }

        private static async Task Send(MessageWebSocket socket, SemaphoreSlim sending, SocketMessageType type, byte[] data)
        {
            await sending.WaitAsync();
            try
            {
                socket.Control.MessageType = type;
                using (var writer = new DataWriter(socket.OutputStream))
                {
                    writer.WriteBytes(data);
                    await writer.StoreAsync();
                    writer.DetachStream();
                }
            }
            finally { sending.Release(); }
        }

        private static string LocalAddress()
        {
            var host = NetworkInformation.GetHostNames()
                .FirstOrDefault(h => h.Type == HostNameType.Ipv4 && h.IPInformation != null);
            return host == null ? "<phone IP>" : host.CanonicalName;
        }

        private string StatusPage()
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
                + "<p><a href='/portfolio/'>Portfolio</a></p>";
        }
    }
}
