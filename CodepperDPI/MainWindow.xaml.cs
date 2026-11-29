using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WF = System.Windows.Forms;

namespace CodepperDPI
{
    public partial class MainWindow : Window
    {
        // Türkiye'deki sağlayıcılar için ayarlar; kaynak: SplitWire-Turkey zapret ön ayarları
        static readonly (string Name, string Args)[] Profiles =
        {
            ("Türk Telekom", "--wf-tcp=80,443 --wf-udp=443,50000,50100 --dpi-desync=fake --dpi-desync-ttl=4"),
            ("Türk Telekom (alternatif)", "--wf-tcp=80,443 --wf-udp=443,50000,50100 --dpi-desync=fake --dpi-desync-ttl=3"),
            ("Superonline", "--wf-tcp=80,443 --wf-udp=443,50000,50100 --dpi-desync=fake --dpi-desync-fooling=md5sig"),
            ("Superonline (alternatif)", "--wf-tcp=80,443 --wf-udp=443,50000-50099 --dpi-desync=fake --dpi-desync-fooling=md5sig --dpi-desync-ttl=3"),
            ("Kablonet", "--wf-tcp=80,443 --wf-udp=443,50000,50100 --dpi-desync=fake --dpi-desync-ttl=4"),
            ("Turkcell (mobil)", "--wf-tcp=80,443 --wf-udp=443,50000,50100 --dpi-desync=fake --dpi-desync-ttl=1 --dpi-desync-autottl=3"),
            ("Vodafone (mobil)", "--wf-tcp=80,443 --wf-udp=443,50000,50100 --dpi-desync=multisplit --dpi-desync-split-pos=2"),
        };

        static readonly string SettingsFile = Path.Combine(App.DataDir, "settings.txt");
        readonly bool shotMode;
        WF.NotifyIcon tray;
        WF.ToolStripMenuItem trayToggle;
        bool on, busy, loading = true, tipShown, cleaned;

        public MainWindow(string shotPath, bool shotOn)
        {
            InitializeComponent();
            foreach (var p in Profiles) ProfileBox.Items.Add(p.Name);
            ProfileBox.SelectedIndex = 0;
            VersionText.Text = "v1.1.0";

            if (shotPath != null)
            {
                shotMode = true;
                on = shotOn;
                Render();
                if (shotOn) SetTest(true, "discord.com erişilebilir");
                Loaded += (s, e) =>
                {
                    var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) }; // animasyon bitsin
                    t.Tick += (a, b) => { t.Stop(); SaveShot(shotPath); Application.Current.Shutdown(); };
                    t.Start();
                };
                return;
            }

            LoadSettings();
            AutoBox.IsChecked = Autostart.Exists();
            loading = false;

            Engine.KillStray();
            try { Dns.Restore(); } catch { } // önceki çökmeden kalan DNS ayarını geri al
            Engine.Crashed += () => Dispatcher.BeginInvoke(new Action(async () =>
            {
                if (!on || busy) return;
                await TurnOff();
                SetTest(false, "Motor beklenmedik şekilde durdu.");
            }));

            InitTray();
            Render();
            string conflict = Engine.ConflictingService();
            if (conflict != null) SetTest(false, "\"" + conflict + "\" hizmeti çalışıyor ve çakışır. Önce onu kaldır.");
        }

        /// <summary>Windows açılışında: pencere göstermeden tepside başla ve aç.</summary>
        public async void StartInBackground() { await TurnOn(); }

        // ---------- Aç / kapa ----------

        async void Power_Click(object sender, RoutedEventArgs e)
        {
            if (busy) return;
            if (on) await TurnOff(); else await TurnOn();
        }

        async Task TurnOn()
        {
            string blocker = Blocker();
            if (blocker != null) { SetTest(false, blocker); return; }
            busy = true; Render(); SaveSettings();
            try
            {
                if (DnsBox.IsChecked == true) await Task.Run(() => Dns.Apply());
                bool ok = await TryProfile(ProfileBox.SelectedIndex);
                if (!Engine.Running) throw new Exception("Motor başlatılamadı. Antivirüs engelliyor olabilir.");
                on = true; busy = false; Render();
                SetTest(ok, ok ? "discord.com erişilebilir"
                               : "Açık, ama discord.com'a ulaşılamadı. Başka profil seç ya da Otomatik bul'a bas.");
            }
            catch (Exception ex)
            {
                await TurnOff();
                SetTest(false, ex.Message);
            }
        }

        async Task TurnOff()
        {
            busy = true;
            Engine.Stop();
            try { await Task.Run(() => Dns.Restore()); } catch { }
            on = false; busy = false; Render();
            SetTest(null, "Hazır");
        }

        /// <summary>Bu bilgisayarda çalışamayacaksa nedenini döndürür, yoksa null.</summary>
        static string Blocker()
        {
            // WinDivert sürücüsü yalnızca x64; ARM Windows 11 cihazlarda yüklenmez
            if (!Environment.Is64BitOperatingSystem || RuntimeInformation.OSArchitecture == Architecture.Arm64)
                return "Bu işlemci desteklenmiyor: yalnızca 64-bit Intel/AMD bilgisayarlarda çalışır.";
            if (!File.Exists(Engine.Exe)) return "Motor dosyaları eksik (engine klasörü). Antivirüs silmiş olabilir.";
            return null;
        }

        /// <summary>Profili başlatır ve discord.com'a ulaşılıp ulaşılmadığını döndürür.</summary>
        async Task<bool> TryProfile(int index)
        {
            Engine.Start(Profiles[index].Args);
            await Task.Delay(1200);
            return Engine.Running && await Task.Run(() => Net.Probe());
        }

        async void Find_Click(object sender, RoutedEventArgs e)
        {
            if (busy) return;
            string blocker = Blocker();
            if (blocker != null) { SetTest(false, blocker); return; }
            busy = true; Render();
            try
            {
                if (DnsBox.IsChecked == true) await Task.Run(() => Dns.Apply());
                for (int i = 0; i < Profiles.Length; i++)
                {
                    ProfileBox.SelectedIndex = i;
                    StatusSub.Text = "Deneniyor: " + Profiles[i].Name;
                    if (!await TryProfile(i)) continue;
                    on = true; busy = false; Render(); SaveSettings();
                    SetTest(true, "Çalışan profil bulundu: " + Profiles[i].Name);
                    return;
                }
                await TurnOff();
                SetTest(false, "Hiçbir profil çalışmadı. Antivirüsü ve çakışan uygulamaları (WARP, GoodbyeDPI) kontrol et.");
            }
            catch (Exception ex)
            {
                await TurnOff();
                SetTest(false, ex.Message);
            }
        }

        // ---------- Ayarlar ----------

        async void Profile_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (loading || busy) return;
            SaveSettings();
            if (on) await TurnOn(); // yeni profille yeniden başlat
        }

        async void Dns_Click(object sender, RoutedEventArgs e)
        {
            SaveSettings();
            if (!on) return;
            bool apply = DnsBox.IsChecked == true;
            try { await Task.Run(() => { if (apply) Dns.Apply(); else Dns.Restore(); }); }
            catch (Exception ex) { SetTest(false, "DNS değiştirilemedi: " + ex.Message); }
        }

        void Auto_Click(object sender, RoutedEventArgs e)
        {
            bool want = AutoBox.IsChecked == true;
            if (Autostart.Set(want)) return;
            AutoBox.IsChecked = !want;
            SetTest(false, "Açılış ayarı değiştirilemedi.");
        }

        void LoadSettings()
        {
            try
            {
                var s = File.ReadAllLines(SettingsFile);
                int i = int.Parse(s[0]);
                if (i >= 0 && i < Profiles.Length) ProfileBox.SelectedIndex = i;
                DnsBox.IsChecked = s[1] == "1";
            }
            catch { /* ilk açılış: varsayılanlar */ }
        }

        void SaveSettings()
        {
            try { File.WriteAllLines(SettingsFile, new[] { ProfileBox.SelectedIndex.ToString(), DnsBox.IsChecked == true ? "1" : "0" }); }
            catch { }
        }

        // ---------- Görünüm ----------

        void Render()
        {
            var accent = (Brush)FindResource("Accent");
            var muted = (Brush)FindResource("Muted");
            Ring.Stroke = on || busy ? accent : new SolidColorBrush(Color.FromRgb(0x2A, 0x2E, 0x38));
            PowerIcon.Stroke = on ? Brushes.White : muted;
            Glow.BeginAnimation(OpacityProperty, new DoubleAnimation(on ? 1 : 0, TimeSpan.FromMilliseconds(350)));
            if (busy)
                Ring.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0.35, TimeSpan.FromMilliseconds(600)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever });
            else
                Ring.BeginAnimation(OpacityProperty, null);

            StatusTitle.Text = busy ? "Bağlanıyor…" : on ? "Açık" : "Kapalı";
            StatusSub.Text = busy ? "Birkaç saniye sürer" : on ? "Engelli sitelere erişim açık" : "Açmak için düğmeye bas";
            FindBtn.IsEnabled = ProfileBox.IsEnabled = !busy;

            if (tray == null) return;
            tray.Text = "Codepper DPI: " + (on ? "Açık" : "Kapalı");
            trayToggle.Text = on ? "Kapat" : "Aç";
        }

        void SetTest(bool? ok, string text)
        {
            TestDot.Fill = (Brush)FindResource(ok == true ? "Ok" : ok == false ? "Danger" : "Muted");
            TestText.Text = text;
        }

        void SaveShot(string path)
        {
            var bmp = new RenderTargetBitmap((int)ActualWidth, (int)ActualHeight, 96, 96, PixelFormats.Pbgra32);
            bmp.Render((Visual)Content);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(bmp));
            using (var f = File.Create(path)) enc.Save(f);
        }

        // ---------- Pencere ve tepsi ----------

        void Title_Drag(object sender, MouseButtonEventArgs e) { DragMove(); }
        void Min_Click(object sender, RoutedEventArgs e) { WindowState = WindowState.Minimized; }

        void Close_Click(object sender, RoutedEventArgs e)
        {
            Hide(); // kapatmaz: tepside çalışmaya devam eder
            if (tipShown || tray == null) return;
            tipShown = true;
            tray.ShowBalloonTip(3000, "Codepper DPI", "Arka planda çalışıyor. Tamamen kapatmak için simgeye sağ tıkla.", WF.ToolTipIcon.None);
        }

        void ShowWindow()
        {
            Show();
            WindowState = WindowState.Normal;
            Activate();
        }

        void InitTray()
        {
            trayToggle = new WF.ToolStripMenuItem("Aç", null, (s, e) => Power_Click(null, null));
            var menu = new WF.ContextMenuStrip();
            menu.Items.Add(new WF.ToolStripMenuItem("Göster", null, (s, e) => ShowWindow()));
            menu.Items.Add(trayToggle);
            menu.Items.Add(new WF.ToolStripSeparator());
            menu.Items.Add(new WF.ToolStripMenuItem("Çıkış", null, (s, e) => Application.Current.Shutdown()));
            tray = new WF.NotifyIcon
            {
                Icon = System.Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location),
                Visible = true,
                ContextMenuStrip = menu
            };
            tray.MouseClick += (s, e) => { if (e.Button == WF.MouseButtons.Left) ShowWindow(); };
        }

        /// <summary>Çıkışta her şeyi eski haline döndürür. Birden çok kez çağrılabilir.</summary>
        public void Cleanup()
        {
            if (cleaned || shotMode) return;
            cleaned = true;
            Engine.Stop();
            try { Dns.Restore(); } catch { }
            if (tray != null) { tray.Visible = false; tray.Dispose(); }
        }
    }
}
