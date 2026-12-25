using System;
using System.IO;
using System.Linq;
using Windows.ApplicationModel.Activation;
using Windows.Devices.Power;
using Windows.Networking;
using Windows.Networking.Connectivity;
using Windows.Networking.Sockets;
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
        private TextBlock status;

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
            panel.Children.Add(status);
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
                reset.Click += (s, e) => status.Text = info + "\n\nAdmin password (write it down now):\n" + server.NewPassword();
            }
            catch (Exception error)
            {
                status.Text = "Server failed to start:\n" + error.Message;
            }
        }

        private async System.Threading.Tasks.Task<StreamSocketListener> Listen(string port, bool isAdmin)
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
