using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Net;
using System.Net.Sockets;
using System.ServiceProcess;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace CodepperDPI
{
    /// <summary>zapret (winws.exe) sürecini başlatır ve durdurur.</summary>
    static class Engine
    {
        static readonly string Dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "engine");
        public static readonly string Exe = Path.Combine(Dir, "winws.exe");
        static Process proc;

        /// <summary>Motor biz durdurmadan kapanırsa tetiklenir.</summary>
        public static event Action Crashed;

        public static bool Running { get { var p = proc; return p != null && !p.HasExited; } }

        public static void Start(string args)
        {
            Stop();
            // exclude.txt göreli veriliyor: çalışma klasörü engine, böylece yoldaki boşluk/Türkçe karakter sorun olmaz
            var p = Process.Start(new ProcessStartInfo(Exe, args + " --hostlist-exclude=exclude.txt")
            {
                WorkingDirectory = Dir,
                UseShellExecute = false,
                CreateNoWindow = true
            });
            p.EnableRaisingEvents = true;
            p.Exited += (s, e) =>
            {
                if (!ReferenceEquals(proc, p)) return; // biz durdurduk
                proc = null;
                Crashed?.Invoke();
            };
            proc = p;
        }

        public static void Stop()
        {
            var p = proc;
            proc = null;
            Kill(p);
        }

        /// <summary>Önceki çalışmadan (çökme vb.) kalan kendi winws sürecimizi kapatır.</summary>
        public static void KillStray()
        {
            foreach (var p in Process.GetProcessesByName("winws"))
            {
                try
                {
                    if (string.Equals(p.MainModule.FileName, Exe, StringComparison.OrdinalIgnoreCase)) Kill(p);
                }
                catch { /* başka kullanıcının süreci: dokunma */ }
            }
        }

        static void Kill(Process p)
        {
            if (p == null) return;
            try { if (!p.HasExited) { p.Kill(); p.WaitForExit(3000); } } catch { }
        }

        /// <summary>Aynı sürücüyü kullanan ve çakışacak hizmetlerden çalışanı döndürür, yoksa null.</summary>
        public static string ConflictingService()
        {
            foreach (var name in new[] { "GoodbyeDPI", "zapret", "winws1" })
            {
                try
                {
                    using (var sc = new ServiceController(name))
                        if (sc.Status == ServiceControllerStatus.Running) return name;
                }
                catch { /* hizmet yok */ }
            }
            return null;
        }
    }

    /// <summary>
    /// Açıkken DNS sorgularını şifreli (DoH) gönderir, kapatınca eski ayarı geri yükler.
    /// Düz DNS yetmez: Türk Telekom 53. portu yakalayıp 1.1.1.1'e giden sorguya bile sahte adres döndürüyor.
    /// Eski ayar değişiklikten ÖNCE diske yazılır; uygulama çökerse sonraki açılışta geri alınır.
    /// </summary>
    static class Dns
    {
        static readonly string Backup = Path.Combine(App.DataDir, "dns-backup.txt");
        const string Reg4 = @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\";
        const string Reg6 = @"SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters\Interfaces\";
        // ikinci adresler yedek: uygulama çökerse internet tamamen kesilmesin
        static readonly string[] V4 = { "127.0.0.1", "1.1.1.1" };
        static readonly string[] V6 = { "::1", "2606:4700:4700::1111" };

        public static void Apply()
        {
            DohProxy.Start();
            if (File.Exists(Backup)) return; // zaten uygulanmış: asıl yedeğin üstüne yazma
            var targets = Adapters().Where(a => a["DefaultIPGateway"] != null).ToList();
            var lines = new List<string>();
            foreach (var a in targets)
            {
                string id = (string)a["SettingID"];
                // boş = otomatik (DHCP)
                lines.Add(id + "|" + ReadReg(Reg4 + id) + "|" + a["InterfaceIndex"] + "|" + ReadReg(Reg6 + id));
            }
            File.WriteAllLines(Backup, lines);
            foreach (var a in targets)
            {
                Set4(a, V4);
                Set6(a["InterfaceIndex"].ToString(), V6);
            }
            Flush();
        }

        public static void Restore()
        {
            if (File.Exists(Backup))
            {
                var saved = File.ReadAllLines(Backup).Select(l => l.Split('|')).Where(p => p.Length >= 2)
                                .ToDictionary(p => p[0], p => p);
                // shortcut: o an devre dışı olan bağdaştırıcı geri alınamaz; gerekirse DNS elle "otomatik" yapılır.
                foreach (var a in Adapters())
                {
                    string[] p;
                    if (!saved.TryGetValue((string)a["SettingID"], out p)) continue;
                    Set4(a, Split(p[1]));
                    if (p.Length == 4) Set6(p[2], Split(p[3])); // v1.0 yedeğinde IPv6 yok
                }
                File.Delete(Backup);
                Flush();
            }
            DohProxy.Stop();
        }

        static string ReadReg(string key)
        {
            using (var k = Registry.LocalMachine.OpenSubKey(key))
                return k == null ? "" : k.GetValue("NameServer") as string ?? "";
        }

        static string[] Split(string s)
        {
            var r = s.Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return r.Length == 0 ? null : r;
        }

        static List<ManagementObject> Adapters()
        {
            using (var s = new ManagementObjectSearcher("SELECT * FROM Win32_NetworkAdapterConfiguration WHERE IPEnabled = TRUE"))
                return s.Get().Cast<ManagementObject>().ToList();
        }

        static void Set4(ManagementObject adapter, string[] servers)
        {
            var p = adapter.GetMethodParameters("SetDNSServerSearchOrder");
            p["DNSServerSearchOrder"] = servers; // null = otomatiğe (DHCP) dön
            adapter.InvokeMethod("SetDNSServerSearchOrder", p, null);
        }

        static void Set6(string ifIndex, string[] servers)
        {
            if (servers == null) { Run("netsh", "interface ipv6 set dnsservers name=" + ifIndex + " source=dhcp"); return; }
            Run("netsh", "interface ipv6 set dnsservers name=" + ifIndex + " source=static address=" + servers[0] + " validate=no");
            for (int i = 1; i < servers.Length; i++)
                Run("netsh", "interface ipv6 add dnsservers name=" + ifIndex + " address=" + servers[i] + " validate=no");
        }

        static void Flush() { Run("ipconfig", "/flushdns"); }

        static void Run(string exe, string args)
        {
            try
            {
                using (var p = Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = false, CreateNoWindow = true }))
                    p.WaitForExit(5000);
            }
            catch { }
        }
    }

    /// <summary>
    /// Yerel DNS sunucusu: 127.0.0.1:53 ve [::1]:53'e gelen sorguyu olduğu gibi HTTPS üzerinden (DoH, RFC 8484) iletir.
    /// shortcut: yalnızca UDP; 512 bayttan büyük yanıtta TCP'ye düşen istemci yanıt alamaz, gerekirse TCP dinleyici eklenmeli.
    /// </summary>
    static class DohProxy
    {
        static readonly string[] Upstreams = { "https://1.1.1.1/dns-query", "https://8.8.8.8/dns-query" };
        static UdpClient v4, v6;
        static volatile bool running;

        public static void Start()
        {
            if (running) return;
            try { v4 = new UdpClient(new IPEndPoint(IPAddress.Loopback, 53)); }
            catch (SocketException) { throw new Exception("53 numaralı port başka bir program tarafından kullanılıyor; şifreli DNS başlatılamadı."); }
            try { v6 = new UdpClient(new IPEndPoint(IPAddress.IPv6Loopback, 53)); } catch { v6 = null; }
            running = true;
            Pump(v4);
            if (v6 != null) Pump(v6);
        }

        public static void Stop()
        {
            running = false;
            if (v4 != null) v4.Close();
            if (v6 != null) v6.Close();
            v4 = v6 = null;
        }

        static async void Pump(UdpClient c)
        {
            while (running)
            {
                UdpReceiveResult q;
                try { q = await c.ReceiveAsync().ConfigureAwait(false); }
                catch (ObjectDisposedException) { return; }
                catch { await Task.Delay(20).ConfigureAwait(false); continue; } // Windows, alıcı kapanınca UDP'de 10054 fırlatır
                var _ = Task.Run(() => Answer(c, q));
            }
        }

        static void Answer(UdpClient c, UdpReceiveResult q)
        {
            foreach (var url in Upstreams)
            {
                try
                {
                    var r = (HttpWebRequest)WebRequest.Create(url);
                    r.Method = "POST";
                    r.ContentType = r.Accept = "application/dns-message";
                    r.Timeout = 4000;
                    r.Proxy = null;
                    using (var s = r.GetRequestStream()) s.Write(q.Buffer, 0, q.Buffer.Length);
                    using (var resp = r.GetResponse())
                    using (var ms = new MemoryStream())
                    {
                        resp.GetResponseStream().CopyTo(ms);
                        c.Send(ms.GetBuffer(), (int)ms.Length, q.RemoteEndPoint);
                        return;
                    }
                }
                catch { /* sıradaki sunucuyu dene */ }
            }
        }
    }

    static class Net
    {
        /// <summary>discord.com ile TLS kurulabiliyor mu? Engel varken el sıkışma yarıda kesilir.</summary>
        public static bool Probe()
        {
            try
            {
                var r = (HttpWebRequest)WebRequest.Create("https://discord.com/");
                r.Method = "HEAD";
                r.Timeout = 6000;
                r.Proxy = null;
                r.KeepAlive = false;
                r.AllowAutoRedirect = false;
                r.ConnectionGroupName = Guid.NewGuid().ToString(); // eski bağlantıyı yeniden kullanma
                using (r.GetResponse()) { }
                return true;
            }
            catch (WebException ex) { return ex.Response != null; } // 403 gibi bir yanıt da "ulaşıldı" demek
            catch { return false; }
        }
    }

    /// <summary>"Windows açılışında başlat": yönetici izniyle sessiz açılması için Zamanlanmış Görev.</summary>
    static class Autostart
    {
        const string Task = "CodepperDPI";
        // shortcut: görev exe'nin o anki yolunu tutar; klasörü taşırsan anahtarı kapatıp yeniden aç.
        // shortcut: schtasks varsayılanı pilde başlatmaz; dizüstünde gerekirse XML ile görev tanımına geçilmeli.
        public static bool Exists() { return Run("/Query /TN " + Task) == 0; }

        public static bool Set(bool enabled)
        {
            string exe = Process.GetCurrentProcess().MainModule.FileName;
            return Run(enabled
                ? "/Create /TN " + Task + " /TR \"\\\"" + exe + "\\\" --autostart\" /SC ONLOGON /RL HIGHEST /F"
                : "/Delete /TN " + Task + " /F") == 0;
        }

        static int Run(string args)
        {
            try
            {
                using (var p = Process.Start(new ProcessStartInfo("schtasks", args) { UseShellExecute = false, CreateNoWindow = true }))
                {
                    p.WaitForExit(10000);
                    return p.ExitCode;
                }
            }
            catch { return -1; }
        }
    }
}
