using System;
using System.IO;
using System.Net;
using System.Threading;
using System.Windows;

namespace CodepperDPI
{
    public partial class App : Application
    {
        public static readonly string DataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CodepperDPI");

        Mutex single;
        MainWindow window;

        void App_Startup(object sender, StartupEventArgs e)
        {
            Directory.CreateDirectory(DataDir);
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            ServicePointManager.DefaultConnectionLimit = 16; // eşzamanlı DNS sorguları sıraya girmesin
            ServicePointManager.Expect100Continue = false;
            ServicePointManager.DnsRefreshTimeout = 0; // DNS değişince test eski adresi kullanmasın

            // --shot <dosya> [--on]: arayüzün görüntüsünü kaydedip çıkar (görsel kontrol için, sisteme dokunmaz)
            string shot = null;
            bool shotOn = false, autostart = false;
            for (int i = 0; i < e.Args.Length; i++)
            {
                if (e.Args[i] == "--shot" && i + 1 < e.Args.Length) shot = e.Args[++i];
                else if (e.Args[i] == "--on") shotOn = true;
                else if (e.Args[i] == "--autostart") autostart = true;
            }

            if (shot == null)
            {
                bool fresh;
                single = new Mutex(true, "CodepperDPI.SingleInstance", out fresh);
                if (!fresh) { Shutdown(); return; } // zaten açık (tepside)
            }

            window = new MainWindow(shot, shotOn);
            MainWindow = window;
            if (autostart) window.StartInBackground(); else window.Show();
        }

        void App_Exit(object sender, ExitEventArgs e) { window?.Cleanup(); }
        void App_SessionEnding(object sender, SessionEndingCancelEventArgs e) { window?.Cleanup(); }

        void App_Crash(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {
            window?.Cleanup(); // çökse bile motoru durdur, DNS'i geri al
            MessageBox.Show(e.Exception.Message, "Codepper DPI", MessageBoxButton.OK, MessageBoxImage.Error);
            e.Handled = true;
            Shutdown();
        }
    }
}
