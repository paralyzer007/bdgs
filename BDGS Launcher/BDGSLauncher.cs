// BDGS Launcher 2.0 - downloads the BDGS [SAB] custom maps from the fastdl (Cloudflare R2 via Worker).
// 2.0 (2026-11-21): new modern window (dark theme, BDGS logo, progress card, map list with real names
//      like "Hangar 18 (mp_area51)", Play button). Same download logic as 1.1.1:
//      - the map list comes from the fastdl (maps.txt), so new maps need no new launcher
//      - a file is downloaded again when the fastdl has a newer one; downloads resume after a stop
// Target: .NET Framework 4.5+ (built into Windows 10/11). Build: build.sh (Mono mcs against the real 4.5 API).
// Test without a window:  "BDGS Launcher.exe" --cli
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("BDGS Launcher")]
[assembly: AssemblyProduct("BDGS Launcher")]
[assembly: AssemblyDescription("Downloads BDGS [SAB] custom maps")]
[assembly: AssemblyCompany("BDGS")]
[assembly: AssemblyVersion("2.0.0.0")]
[assembly: AssemblyFileVersion("2.0.0.0")]

static class Launcher
{
    public const string Version = "2.0";
    const string BaseUrl = "https://iw4x-fastdl.ahmed-shahjada.workers.dev/";

    // Used only if the fastdl's map list (maps.txt) can't be read.
    static readonly string[] BuiltInMaps = {
        "mp_afghan", "mp_derail", "mp_estate", "mp_favela", "mp_highrise", "mp_invasion",
        "mp_checkpoint", "mp_quarry", "mp_rundown", "mp_rust", "mp_boneyard", "mp_nightshift",
        "mp_subbase", "mp_terminal", "mp_underpass", "mp_brecourt", "mp_crash", "mp_overgrown",
        "mp_compact", "mp_storm", "mp_abandon", "mp_fuel2", "mp_strike", "mp_trailerpark",
        "mp_vacant", "mp_nuked", "mp_bloc", "mp_bog_sh", "mp_cargoship", "mp_cross_fire",
        "mp_crash_snow", "mp_killhouse", "mp_cargoship_sh", "mp_shipment_long", "mp_rust_long", "mp_firingrange",
        "mp_storm_spring", "mp_fav_tropical", "mp_estate_tropical", "mp_crash_tropical", "mp_bloc_sh", "mp_backlot",
        "mp_shipment", "mp_broadcast", "mp_carentan", "mp_citystreets", "mp_convoy", "mp_countdown",
        "mp_farm", "mp_pipeline", "mp_showdown", "mp_dome", "mp_hardhat", "mp_paris",
        "mp_plaza2", "mp_seatown", "mp_village", "mp_alpha", "mp_bravo", "oilrig",
        "co_hunted", "mp_aground_ss", "mp_bootleg", "mp_burn_ss", "mp_carbon", "mp_cement",
        "mp_courtyard_ss", "mp_csgo_monastery", "mp_hillside_ss", "mp_interchange", "mp_italy", "mp_lambeth",
        "mp_meteora", "mp_moab", "mp_mogadishu", "mp_nola", "mp_overwatch", "mp_qadeem",
        "mp_rasalem", "mp_roughneck", "mp_shipbreaker", "mp_creek",
        "mp_six_ss", "mp_radar", "mp_morningwood", "mp_boardwalk", "mp_crosswalk_ss", "mp_restrepo_ss",
        "mp_park", "mp_exchange"
    };

    // Real map names (same as the IW4MAdmin map picker). Maps not listed here get the name from their .arena file.
    static readonly Dictionary<string, string> Names = new Dictionary<string, string> {
{"mp_afghan","Afghan"}, {"mp_aground_ss","Aground"}, {"mp_convoy","Ambush"}, {"mp_plaza2","Arkaden"}, {"mp_array","Array"}, {"mp_backlot","Backlot"}, {"mp_complex","Bailout"}, {"mp_mogadishu","Bakaara"}, {"mp_berlinwall2","Berlin Wall"}, {"mp_morningwood","Black Box"}, {"mp_bloc","Bloc"}, {"mp_boardwalk","Boardwalk"}, {"mp_bog_sh","Bog"}, {"mp_bootleg","Bootleg"}, {"mp_broadcast","Broadcast"}, {"mp_carbon","Carbon"}, {"mp_abandon","Carnival"}, {"mp_storm_spring","Chemical Plant"}, {"mp_carentan","Chinatown"}, {"mp_gridlock","Convoy"}, {"mp_countdown","Countdown"}, {"mp_cracked","Cracked"}, {"mp_crash","Crash"}, {"mp_crash_tropical","Crash Tropical"}, {"mp_creek","Creek"}, {"mp_crisis","Crisis"}, {"mp_cross_fire","Crossfire"}, {"mp_shipbreaker","Decommission"}, {"mp_derail","Derail"}, {"mp_discovery","Discovery"}, {"mp_citystreets","District"}, {"mp_dome","Dome"}, {"mp_farm","Downpour"}, {"mp_exchange","Downturn"}, {"mp_drivein","Drive-In"}, {"mp_courtyard_ss","Erosion"}, {"mp_estate","Estate"}, {"mp_estate_tropical","Estate Tropical"}, {"mp_lambeth","Fallen"}, {"mp_favela","Favela"}, {"mp_fav_tropical","Favela Tropical"}, {"mp_firingrange","Firing Range"}, {"mp_firingrange_bo1","Firing Range"}, {"mp_bloc_sh","Forgotten City"}, {"mp_cement","Foundation"}, {"mp_cargoship_sh","Freighter"}, {"mp_fuel2","Fuel"}, {"mp_hillside_ss","Getaway"}, {"mp_duga","Grid"}, {"mp_moab","Gulch"}, {"mp_area51","Hangar 18"}, {"mp_hanoi","Hanoi"}, {"mp_hardhat","Hardhat"}, {"mp_cairo","Havana"}, {"mp_golfcourse","Hazard"}, {"mp_highrise","Highrise"}, {"mp_hotel","Hotel"}, {"co_hunted","HUNTED"}, {"mp_interchange","Interchange"}, {"mp_crosswalk_ss","Intersection"}, {"mp_invasion","Invasion"}, {"mp_havoc","Jungle"}, {"mp_checkpoint","Karachi"}, {"mp_killhouse","Killhouse"}, {"mp_kowloon","Kowloon"}, {"mp_cosmodrome","Launch"}, {"mp_park","Liberation"}, {"mp_alpha","Lockdown"}, {"mp_restrepo_ss","Lookout"}, {"mp_bravo","Mission"}, {"mp_csgo_monastery","Monastery"}, {"mp_nuked","Nuketown"}, {"mp_nuked_bo1","Nuketown"}, {"mp_qadeem","Oasis"}, {"mp_roughneck","Off Shore"}, {"oilrig","Oil Rig"}, {"mp_radar","Outpost"}, {"mp_overgrown","Overgrown"}, {"mp_overwatch","Overwatch"}, {"mp_nola","Parish"}, {"mp_italy","Piazza"}, {"mp_pipeline","Pipeline"}, {"mp_quarry","Quarry"}, {"mp_radiation","Radiation"}, {"mp_rasalem","Rasalem"}, {"mp_paris","Resistance"}, {"mp_rundown","Rundown"}, {"mp_rust","Rust"}, {"mp_rust_long","Rust Long"}, {"mp_compact","Salvage"}, {"mp_meteora","Sanctuary"}, {"mp_boneyard","Scrapyard"}, {"mp_seatown","Seatown"}, {"mp_shipment","Shipment"}, {"mp_shipment_long","Shipment Long"}, {"mp_showdown","Showdown"}, {"mp_silo","Silo"}, {"mp_nightshift","Skidrow"}, {"mp_stadium","Stadium"}, {"mp_outskirts","Stockpile"}, {"mp_storm","Storm"}, {"mp_strike","Strike"}, {"mp_subbase","Sub Base"}, {"mp_mountain","Summit"}, {"mp_terminal","Terminal"}, {"mp_trailerpark","Trailer Park"}, {"mp_burn_ss","U-Turn"}, {"mp_underground","Underground"}, {"mp_underpass","Underpass"}, {"mp_vacant","Vacant"}, {"mp_villa","Villa"}, {"mp_village","Village"}, {"mp_six_ss","Vortex"}, {"mp_brecourt","Wasteland"}, {"mp_cargoship","Wet Work"}, {"mp_crash_snow","Winter Crash"}, {"mp_russianbase","WMD"}, {"mp_zoo","Zoo"}
    };

    static readonly string[] FilePatterns = { "{0}.ff", "{0}_load.ff", "{0}.iwd", "{0}.arena" };

    public enum MapState { Checking, Ready, Queued, Downloading, Done, Failed }
    public class MapRow { public string Code, Name; public MapState State = MapState.Checking; public long Bytes, BytesDone; }
    class Item { public MapRow Row; public string Map, Name, Url, Dest; public long Size; public DateTime Changed; }

    // ---- shared state, read by the window every few ms (written only by the worker thread)
    public static readonly object Lock = new object();
    public static readonly List<MapRow> Rows = new List<MapRow>();
    public static string Phase = "Starting...";        // big status text
    public static string Detail = "";                   // line under the bar
    public static string Current = "";                  // the file being downloaded
    public static double Fraction;                      // 0..1 for the bar
    public static bool Finished, Failed, CanPlay;
    public static string GameDir;
    public static int CustomCount, UpToDate, ToDownload;

    static long doneBytes, totalBytes, movedBytes;
    static readonly Stopwatch clock = new Stopwatch();
    static bool cli;

    [STAThread]
    static int Main(string[] args)
    {
        ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; // TLS 1.2
        ServicePointManager.DefaultConnectionLimit = 8;
        cli = Array.IndexOf(args, "--cli") >= 0;
        if (cli)
        {
            GameDir = FindGameDir(false);
            if (GameDir == null) { Console.WriteLine("No iw4x.exe found (set BDGS_GAMEDIR)."); return 1; }
            Work();
            Console.WriteLine(Failed ? "FAILED: " + Phase + " - " + Detail : "OK: " + Phase + " - " + Detail);
            return Failed ? 1 : 0;
        }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        GameDir = FindGameDir(true);
        if (GameDir == null) return 1;
        var form = new MainForm();
        var worker = new Thread(Work) { IsBackground = true, Name = "download" };
        form.Shown += (s, e) => worker.Start();
        Application.Run(form);
        return Failed ? 1 : 0;
    }

    static void Log(string s) { if (cli) Console.WriteLine(s); }

    public static string NameOf(string code)
    {
        string n;
        return Names.TryGetValue(code, out n) ? n : null;
    }

    // ------------------------------------------------------------------ the work (background thread)
    static void Work()
    {
        try { Run(); }
        catch (Exception e) { Fail("Something went wrong", e.Message); }
        finally { Finished = true; }
    }

    static void Fail(string phase, string detail) { lock (Lock) { Phase = phase; Detail = detail; Failed = true; } Log(phase + ": " + detail); }

    static void Run()
    {
        string baseUrl = Environment.GetEnvironmentVariable("BDGS_BASEURL") ?? BaseUrl;
        string usermaps = Path.Combine(GameDir, "usermaps");

        while (Process.GetProcessesByName("iw4x").Length > 0 && !cli)
        {
            lock (Lock) { Phase = "Close IW4x first"; Detail = "The game is running, so map files can't be updated. This continues by itself when it's closed."; }
            Thread.Sleep(1500);
        }

        // ---- 1. check
        lock (Lock) { Phase = "Checking maps..."; Detail = "Asking the BDGS server which maps it has"; }
        string[] maps = LoadMapList(baseUrl);
        var all = new List<MapRow>();
        foreach (string m in maps) all.Add(new MapRow { Code = m, Name = NameOf(m) ?? m });
        lock (Lock) { Rows.Clear(); Rows.AddRange(all); }
        Log("Checking " + maps.Length + " maps...");

        var todo = new List<Item>();
        var custom = 0;
        try
        {
            for (int i = 0; i < maps.Length; i++)
            {
                string map = maps[i];
                MapRow row;
                lock (Lock) { row = all[i]; Fraction = (double)i / maps.Length; Detail = "Checking " + row.Name + "  (" + (i + 1) + " of " + maps.Length + ")"; }
                bool first = true, need = false;
                long mapBytes = 0;
                foreach (string pat in FilePatterns)
                {
                    string name = string.Format(pat, map);
                    string rel = "usermaps/" + map + "/" + name;
                    DateTime changed;
                    long size = RemoteSize(baseUrl + rel, out changed);
                    if (size < 0) { if (first) break; continue; }   // no .ff = built-in map
                    if (first) { custom++; first = false; }
                    mapBytes += size;
                    string dest = Path.Combine(Path.Combine(usermaps, map), name);
                    if (name.EndsWith(".arena") && NameOf(map) == null) { string ln = ArenaName(baseUrl + rel, dest); if (ln != null) lock (Lock) row.Name = ln; }
                    if (File.Exists(dest) && new FileInfo(dest).Length == size &&
                        (changed == DateTime.MinValue || File.GetLastWriteTimeUtc(dest) >= changed.AddSeconds(-2))) continue;
                    todo.Add(new Item { Row = row, Map = map, Name = name, Url = baseUrl + rel, Dest = dest, Size = size, Changed = changed });
                    need = true;
                }
                lock (Lock)
                {
                    if (first) Rows.Remove(row);                                   // built-in map: not shown
                    else { row.State = need ? MapState.Queued : MapState.Ready; row.Bytes = 0; }
                }
            }
        }
        catch (Exception e)
        {
            Fail("Can't reach the BDGS map server", e.Message + " - check your internet connection and open the launcher again.");
            return;
        }

        foreach (var t in todo) { totalBytes += t.Size; t.Row.Bytes += t.Size; }
        var mapsTodo = new HashSet<string>();
        foreach (var t in todo) mapsTodo.Add(t.Map);
        lock (Lock) { CustomCount = custom; ToDownload = mapsTodo.Count; UpToDate = custom - mapsTodo.Count; Fraction = 1; }
        Log(string.Format("Custom maps: {0}  up to date: {1}  to download: {2} ({3})", custom, custom - mapsTodo.Count, mapsTodo.Count, GB(totalBytes)));

        // ---- 2. download
        if (todo.Count > 0)
        {
            long free = new DriveInfo(Path.GetPathRoot(GameDir)).AvailableFreeSpace;
            if (free < totalBytes + 500L * 1024 * 1024)
            {
                Fail("Not enough disk space", string.Format("Need {0} on {1}, only {2} free.", GB(totalBytes + 500L * 1024 * 1024), Path.GetPathRoot(GameDir), GB(free)));
                return;
            }
            lock (Lock) { Phase = mapsTodo.Count == 1 ? "Downloading 1 map" : "Downloading " + mapsTodo.Count + " maps"; Fraction = 0; }
            clock.Restart();
            for (int n = 0; n < todo.Count; n++)
            {
                var f = todo[n];
                lock (Lock)
                {
                    f.Row.State = MapState.Downloading;
                    Current = f.Row.Name + "  ·  " + f.Map + "  —  " + Part(f.Name) + "  (" + MB(f.Size) + ")   file " + (n + 1) + " of " + todo.Count;
                }
                Log(string.Format("[{0}/{1}] {2} ({3}) - {4}  {5}", n + 1, todo.Count, f.Row.Name, f.Map, Part(f.Name), MB(f.Size)));
                ShowProgress(0);
                try { SaveFile(f); }
                catch (Exception e)
                {
                    lock (Lock) f.Row.State = MapState.Failed;
                    Fail("Download stopped", e.Message + " - open the launcher again to continue where it stopped.");
                    return;
                }
                doneBytes += f.Size;
                lock (Lock)
                {
                    bool last = n + 1 >= todo.Count || todo[n + 1].Row != f.Row;
                    if (last) f.Row.State = MapState.Done;
                }
                ShowProgress(0);
            }
            double secs = Math.Max(1, clock.Elapsed.TotalSeconds);
            lock (Lock)
            {
                Phase = "All maps are ready";
                Detail = string.Format("Downloaded {0} map{1} ({2}) in {3:mm\\:ss}. Start IW4x and join BDGS as usual.",
                    mapsTodo.Count, mapsTodo.Count == 1 ? "" : "s", GB(totalBytes), TimeSpan.FromSeconds((int)secs));
                Current = ""; Fraction = 1; CanPlay = true;
            }
        }
        else lock (Lock) { Phase = "All maps are ready"; Detail = "You already have every BDGS map (" + custom + "). Start IW4x and join BDGS as usual."; Fraction = 1; CanPlay = true; }
        Log(Phase);
    }

    static string Part(string file)
    {
        if (file.EndsWith("_load.ff")) return "loading screen";
        if (file.EndsWith(".ff")) return "map";
        if (file.EndsWith(".iwd")) return "textures";
        return "map info";
    }

    static void ShowProgress(long fileDone)
    {
        long all = doneBytes + fileDone;
        double frac = totalBytes > 0 ? (double)all / totalBytes : 1;
        double secs = Math.Max(0.5, clock.Elapsed.TotalSeconds);
        double bps = movedBytes / secs;
        var eta = bps > 0 ? TimeSpan.FromSeconds((int)((totalBytes - all) / bps)) : TimeSpan.Zero;
        lock (Lock)
        {
            Fraction = frac;
            Detail = string.Format("{0} of {1}   ·   {2}/s   ·   {3} left", GB(all), GB(totalBytes), MB(bps), Eta(eta));
        }
    }

    static string Eta(TimeSpan t)
    {
        if (t.TotalHours >= 1) return string.Format("{0}h {1:00}m", (int)t.TotalHours, t.Minutes);
        if (t.TotalMinutes >= 1) return string.Format("{0}m {1:00}s", (int)t.TotalMinutes, t.Seconds);
        return t.Seconds + "s";
    }

    public static string MB(double b) { return string.Format("{0:N1} MB", b / 1048576.0); }
    public static string GB(double b) { return string.Format("{0:N2} GB", b / 1073741824.0); }

    // ------------------------------------------------------------------ game folder
    public static string FindGameDir(bool ask)
    {
        string cfgDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BDGS");
        string cfg = Path.Combine(cfgDir, "gamedir.txt");
        var candidates = new List<string>();
        string env = Environment.GetEnvironmentVariable("BDGS_GAMEDIR");
        if (env != null) candidates.Add(env);
        candidates.Add(AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/'));
        candidates.Add(Environment.CurrentDirectory);
        try { if (File.Exists(cfg)) candidates.Add(File.ReadAllText(cfg).Trim()); } catch { }
        foreach (string d in candidates)
            if (!string.IsNullOrEmpty(d) && File.Exists(Path.Combine(d, "iw4x.exe"))) return d;
        if (!ask) return null;

        MessageBox.Show("Couldn't find iw4x.exe next to the launcher.\n\nPick your IW4x / MW2 folder (the one that contains iw4x.exe).",
            "BDGS Launcher", MessageBoxButtons.OK, MessageBoxIcon.Information);
        using (var dlg = new FolderBrowserDialog())
        {
            dlg.Description = "Select your IW4x / MW2 folder (the one with iw4x.exe)";
            while (true)
            {
                if (dlg.ShowDialog() != DialogResult.OK) return null;
                if (File.Exists(Path.Combine(dlg.SelectedPath, "iw4x.exe")))
                {
                    try { Directory.CreateDirectory(cfgDir); File.WriteAllText(cfg, dlg.SelectedPath); } catch { }
                    return dlg.SelectedPath;
                }
                MessageBox.Show("iw4x.exe is not in that folder. Try again.", "BDGS Launcher");
            }
        }
    }

    // ------------------------------------------------------------------ http
    static HttpWebRequest NewRequest(string url, string method)
    {
        var r = (HttpWebRequest)WebRequest.Create(url);
        r.Method = method;
        r.UserAgent = "BDGS-Launcher/" + Version;
        r.Timeout = 30000;
        r.ReadWriteTimeout = 60000;
        r.AllowAutoRedirect = true;
        return r;
    }

    // Every map on the fastdl, read from its map list; the built-in list if that can't be read.
    static string[] LoadMapList(string baseUrl)
    {
        try
        {
            var req = NewRequest(baseUrl + "maps.txt", "GET");
            req.Timeout = 20000;
            string text;
            using (var resp = (HttpWebResponse)req.GetResponse())
            using (var rd = new StreamReader(resp.GetResponseStream()))
                text = rd.ReadToEnd();
            var list = new List<string>();
            foreach (string line in text.Split(new char[] { '\n' }))   // char[] form: works on every .NET Framework 4.x
            {
                string n = line.Trim();
                if (n.Length > 0 && n.Length < 64 && System.Text.RegularExpressions.Regex.IsMatch(n, "^[A-Za-z0-9_]+$") && !list.Contains(n)) list.Add(n);
            }
            if (list.Count > 0) return list.ToArray();
        }
        catch { }
        return BuiltInMaps;
    }

    // The map's "longname" from its .arena file (local copy if there, else the small file on the fastdl).
    static string ArenaName(string url, string localPath)
    {
        try
        {
            string text = null;
            if (File.Exists(localPath)) text = File.ReadAllText(localPath);
            else
            {
                var req = NewRequest(url, "GET");
                using (var resp = (HttpWebResponse)req.GetResponse())
                {
                    if (resp.ContentLength > 65536) return null;
                    using (var rd = new StreamReader(resp.GetResponseStream())) text = rd.ReadToEnd();
                }
            }
            var m = System.Text.RegularExpressions.Regex.Match(text, "longname\\s+\"([^\"]{1,40})\"");
            if (!m.Success) return null;
            string n = System.Text.RegularExpressions.Regex.Replace(m.Groups[1].Value, "\\^.", "").Trim();
            return n.Length > 0 && !n.StartsWith("MPUI_") ? n : null;
        }
        catch { return null; }
    }

    // File size on the fastdl (-1 = not there) and when it was put there (MinValue = unknown).
    static long RemoteSize(string url, out DateTime changed)
    {
        changed = DateTime.MinValue;
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                using (var resp = (HttpWebResponse)NewRequest(url, "HEAD").GetResponse())
                {
                    string lm = resp.Headers["Last-Modified"];
                    DateTime t;
                    if (lm != null && DateTime.TryParse(lm, System.Globalization.CultureInfo.InvariantCulture,
                            System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out t))
                        changed = t;
                    return resp.ContentLength;
                }
            }
            catch (WebException e)
            {
                var r = e.Response as HttpWebResponse;
                if (r != null && (r.StatusCode == HttpStatusCode.NotFound || r.StatusCode == HttpStatusCode.Forbidden)) return -1;
                if (attempt >= 3) throw;
                Thread.Sleep(2000);
            }
        }
    }

    static void SaveFile(Item f)
    {
        string part = f.Dest + ".part";
        long rowBase; lock (Lock) rowBase = f.Row.BytesDone;      // this map's files finished before this one
        Directory.CreateDirectory(Path.GetDirectoryName(f.Dest));
        for (int attempt = 1; ; attempt++)
        {
            long have = 0;
            if (File.Exists(part))
            {
                have = new FileInfo(part).Length;
                if (have >= f.Size) { File.Delete(part); have = 0; }
            }
            try
            {
                var req = NewRequest(f.Url, "GET");
                if (have > 0) req.AddRange(have);
                using (var resp = (HttpWebResponse)req.GetResponse())
                {
                    if (have > 0 && resp.StatusCode != HttpStatusCode.PartialContent) have = 0;
                    using (var input = resp.GetResponseStream())
                    using (var output = new FileStream(part, have > 0 ? FileMode.Append : FileMode.Create, FileAccess.Write))
                    {
                        var buf = new byte[1 << 20];
                        long got = have;
                        var tick = Stopwatch.StartNew();
                        int n;
                        while ((n = input.Read(buf, 0, buf.Length)) > 0)
                        {
                            output.Write(buf, 0, n);
                            got += n;
                            movedBytes += n;
                            if (tick.ElapsedMilliseconds >= 200) { ShowProgress(got); lock (Lock) f.Row.BytesDone = rowBase + got; tick.Restart(); }
                        }
                    }
                }
                long len = new FileInfo(part).Length;
                if (len != f.Size) throw new IOException("incomplete download (" + len + " of " + f.Size + " bytes)");
                if (File.Exists(f.Dest)) File.Delete(f.Dest);
                File.Move(part, f.Dest);
                if (f.Changed != DateTime.MinValue) { try { File.SetLastWriteTimeUtc(f.Dest, f.Changed); } catch { } }
                lock (Lock) f.Row.BytesDone = rowBase + f.Size;
                return;
            }
            catch (Exception e)
            {
                if (attempt >= 5) throw;
                lock (Lock) Detail = "Connection problem (" + e.Message + ") - retrying...";
                Log("   retrying: " + e.Message);
                Thread.Sleep(2000 * attempt);
            }
        }
    }

}

// ====================================================================== the window
class MainForm : Form
{
    static readonly Color Bg = Color.FromArgb(14, 17, 21), Card = Color.FromArgb(22, 27, 34), Card2 = Color.FromArgb(28, 34, 43),
        Line = Color.FromArgb(38, 46, 57), Text1 = Color.FromArgb(234, 239, 244), Text2 = Color.FromArgb(143, 160, 178),
        Text3 = Color.FromArgb(98, 114, 131), Lime = Color.FromArgb(163, 230, 53), LimeDark = Color.FromArgb(46, 66, 18),
        Red = Color.FromArgb(255, 120, 120);

    readonly Font fTitle, fSub, fPhase, fBody, fSmall, fRowName, fRowCode, fBtn, fPct;
    readonly Image logo;
    readonly MapList list;
    readonly FlatBtn play, open, close;
    readonly System.Windows.Forms.Timer ui;
    string phase = "", detail = "", current = "";
    double frac;
    bool done, failed, canPlay;

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr hwnd, string app, string idList);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    public MainForm()
    {
        Text = "BDGS Launcher";
        ClientSize = new Size(860, 640);
        MinimumSize = new Size(720, 540);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Bg;
        ForeColor = Text1;
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        string ff = FontExists("Segoe UI Variable Display") ? "Segoe UI Variable Display" : "Segoe UI";
        fTitle = new Font(ff, 20f, FontStyle.Bold);
        fSub = new Font("Segoe UI", 9.5f);
        fPhase = new Font(ff, 16f, FontStyle.Bold);
        fBody = new Font("Segoe UI", 10f);
        fSmall = new Font("Segoe UI", 9f);
        fRowName = new Font("Segoe UI Semibold", 10f);
        fRowCode = new Font("Consolas", 8.5f);
        fBtn = new Font("Segoe UI Semibold", 10f);
        fPct = new Font(ff, 26f, FontStyle.Bold);

        try
        {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("bdgs.ico"))
            {
                if (s != null)
                {
                    var bytes = new MemoryStream(); s.CopyTo(bytes);
                    bytes.Position = 0; Icon = new Icon(bytes);
                }
            }
        }
        catch { }
        try
        {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("bdgs_logo.png"))
                if (s != null) logo = new Bitmap(Image.FromStream(s));
        }
        catch { }

        list = new MapList(this) { Font = fBody };
        Controls.Add(list);
        play = new FlatBtn("▶  Play IW4x", true) { Font = fBtn, Enabled = false };
        open = new FlatBtn("Open maps folder", false) { Font = fBtn };
        close = new FlatBtn("Close", false) { Font = fBtn };
        Controls.Add(play); Controls.Add(open); Controls.Add(close);
        play.Click += (s, e) => StartGame();
        open.Click += (s, e) => { try { string u = Path.Combine(Launcher.GameDir, "usermaps"); Directory.CreateDirectory(u); Process.Start("explorer.exe", "\"" + u + "\""); } catch { } };
        close.Click += (s, e) => Close();
        Resize += (s, e) => DoLayout();
        DoLayout();

        ui = new System.Windows.Forms.Timer { Interval = 120 };
        ui.Tick += (s, e) => Pull();
        ui.Start();
    }

    static bool FontExists(string name)
    {
        using (var f = new Font(name, 10f)) return f.Name == name;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try { int on = 1; if (DwmSetWindowAttribute(Handle, 20, ref on, 4) != 0) DwmSetWindowAttribute(Handle, 19, ref on, 4); } catch { }  // dark title bar (Win10/11)
        try { list.HandleCreated += (s, a) => { try { SetWindowTheme(list.Handle, "DarkMode_Explorer", null); } catch { } }; if (list.IsHandleCreated) SetWindowTheme(list.Handle, "DarkMode_Explorer", null); } catch { }  // dark scrollbar
        try { int c = 0x00151311; DwmSetWindowAttribute(Handle, 35, ref c, 4); } catch { }  // caption colour (Win11)
    }

    // layout constants
    const int Pad = 24, HeaderH = 96, CardH = 150;
    Rectangle CardRect { get { return new Rectangle(Pad, HeaderH, ClientSize.Width - 2 * Pad, CardH); } }

    void DoLayout()
    {
        int w = ClientSize.Width, h = ClientSize.Height;
        int footY = h - 64;
        list.Bounds = new Rectangle(Pad, HeaderH + CardH + 44, w - 2 * Pad, footY - (HeaderH + CardH + 44) - 12);
        close.Bounds = new Rectangle(w - Pad - 96, footY + 12, 96, 40);
        play.Bounds = new Rectangle(close.Left - 12 - 160, footY + 12, 160, 40);
        open.Bounds = new Rectangle(Pad, footY + 12, 170, 40);
        Invalidate();
    }

    void Pull()
    {
        lock (Launcher.Lock)
        {
            phase = Launcher.Phase; detail = Launcher.Detail; current = Launcher.Current; frac = Launcher.Fraction;
            done = Launcher.Finished; failed = Launcher.Failed; canPlay = Launcher.CanPlay;
            list.Sync(Launcher.Rows);
        }
        play.Enabled = canPlay;
        Invalidate(new Rectangle(0, 0, ClientSize.Width, HeaderH + CardH + 44));
        if (done) Text = failed ? "BDGS Launcher - stopped" : "BDGS Launcher - ready";
        else Text = string.Format("BDGS Launcher - {0:0}%", frac * 100);
    }

    void StartGame()
    {
        try
        {
            var psi = new ProcessStartInfo(Path.Combine(Launcher.GameDir, "iw4x.exe")) { WorkingDirectory = Launcher.GameDir, UseShellExecute = true };
            Process.Start(psi);
            Close();
        }
        catch (Exception e) { MessageBox.Show("Couldn't start IW4x: " + e.Message, "BDGS Launcher"); }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        int w = ClientSize.Width;

        // header: logo + title
        if (logo != null) g.DrawImage(logo, new Rectangle(Pad, 22, 56, 56));
        else using (var b = new SolidBrush(Lime)) FillRound(g, b, new Rectangle(Pad, 22, 56, 56), 12);
        TextRenderer.DrawText(g, "BDGS [SAB]", fTitle, new Point(Pad + 72, 22), Text1, TextFormatFlags.NoPadding);
        TextRenderer.DrawText(g, "Map downloader  ·  v" + Launcher.Version, fSub, new Point(Pad + 74, 58), Text2, TextFormatFlags.NoPadding);
        string gd = "Game folder: " + Launcher.GameDir;
        var gs = TextRenderer.MeasureText(gd, fSmall);
        TextRenderer.DrawText(g, gd, fSmall, new Rectangle(w - Pad - Math.Min(gs.Width, 420), 34, Math.Min(gs.Width, 420), 20), Text3, TextFormatFlags.EndEllipsis | TextFormatFlags.Right | TextFormatFlags.PathEllipsis);

        // status card
        var c = CardRect;
        using (var b = new SolidBrush(Card)) FillRound(g, b, c, 14);
        using (var p = new Pen(Line)) DrawRound(g, p, c, 14);
        Color phaseCol = failed ? Red : (canPlay ? Lime : Text1);
        TextRenderer.DrawText(g, phase, fPhase, new Rectangle(c.X + 22, c.Y + 18, c.Width - 170, 34), phaseCol, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        string pct = string.Format("{0:0}%", Math.Floor(frac * 100));
        var ps = TextRenderer.MeasureText(pct, fPct);
        TextRenderer.DrawText(g, pct, fPct, new Point(c.Right - 22 - ps.Width, c.Y + 12), canPlay ? Lime : Text1, TextFormatFlags.NoPadding);

        // progress bar
        var bar = new Rectangle(c.X + 22, c.Y + 66, c.Width - 44, 12);
        using (var b = new SolidBrush(Card2)) FillRound(g, b, bar, 6);
        int fw = (int)Math.Round(bar.Width * Math.Max(0, Math.Min(1, frac)));
        if (fw > 0)
        {
            var fr = new Rectangle(bar.X, bar.Y, Math.Max(fw, 12), bar.Height);
            using (var b = new LinearGradientBrush(new Rectangle(bar.X, bar.Y, bar.Width, bar.Height), Color.FromArgb(132, 204, 22), Color.FromArgb(190, 242, 100), LinearGradientMode.Horizontal))
                FillRound(g, b, fr, 6);
        }
        TextRenderer.DrawText(g, detail, fBody, new Rectangle(c.X + 22, c.Y + 90, c.Width - 44, 22), failed ? Red : Text2, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        TextRenderer.DrawText(g, current, fSmall, new Rectangle(c.X + 22, c.Y + 116, c.Width - 44, 20), Text3, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

        // list heading + counts
        int ly = HeaderH + CardH + 16;
        TextRenderer.DrawText(g, "MAPS", fSmall, new Point(Pad + 2, ly), Text3, TextFormatFlags.NoPadding);
        if (Launcher.CustomCount > 0)
        {
            string counts = string.Format("{0} custom maps   ·   {1} up to date   ·   {2} to download", Launcher.CustomCount, Launcher.UpToDate, Launcher.ToDownload);
            var cs = TextRenderer.MeasureText(counts, fSmall);
            TextRenderer.DrawText(g, counts, fSmall, new Point(w - Pad - cs.Width, ly), Text2, TextFormatFlags.NoPadding);
        }

        // footer line
        using (var p = new Pen(Line)) g.DrawLine(p, 0, ClientSize.Height - 64, w, ClientSize.Height - 64);
    }

    internal static GraphicsPath Round(Rectangle r, int rad)
    {
        var p = new GraphicsPath();
        int d = Math.Min(rad * 2, Math.Min(r.Width, r.Height));
        if (d <= 0) { p.AddRectangle(r); return p; }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
    internal static void FillRound(Graphics g, Brush b, Rectangle r, int rad) { using (var p = Round(r, rad)) g.FillPath(b, p); }
    internal static void DrawRound(Graphics g, Pen pen, Rectangle r, int rad) { using (var p = Round(r, rad)) g.DrawPath(pen, p); }

    // ------------------------------------------------------------------ map list (owner-drawn, newest work on top)
    class MapList : ListBox
    {
        readonly MainForm owner;
        List<Launcher.MapRow> rows = new List<Launcher.MapRow>();
        public MapList(MainForm f)
        {
            owner = f;
            DrawMode = DrawMode.OwnerDrawFixed;
            ItemHeight = 46;
            BorderStyle = BorderStyle.None;
            BackColor = Bg;
            ForeColor = Text1;
            IntegralHeight = false;
            SelectionMode = SelectionMode.None;
        }
        static int Order(Launcher.MapState s)
        {
            switch (s)
            {
                case Launcher.MapState.Downloading: return 0;
                case Launcher.MapState.Failed: return 1;
                case Launcher.MapState.Queued: return 2;
                case Launcher.MapState.Done: return 3;
                case Launcher.MapState.Checking: return 4;
                default: return 5;
            }
        }
        string sig = "";
        public void Sync(List<Launcher.MapRow> src)
        {
            var copy = new List<Launcher.MapRow>(src);
            copy.Sort((a, b) => { int o = Order(a.State) - Order(b.State); return o != 0 ? o : string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase); });
            var sb = new System.Text.StringBuilder();
            foreach (var r in copy) sb.Append(r.Code).Append((int)r.State).Append(r.Name).Append(r.State == Launcher.MapState.Downloading ? r.BytesDone / 1048576 : 0).Append('|');
            string s = sb.ToString();
            if (s == sig) return;
            sig = s;
            bool countChanged = copy.Count != Items.Count;
            rows = copy;
            if (countChanged)
            {
                BeginUpdate();
                Items.Clear();
                for (int i = 0; i < rows.Count; i++) Items.Add(i);
                EndUpdate();
            }
            Invalidate();
        }
        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= rows.Count) return;
            var r = rows[e.Index];
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var rc = new Rectangle(e.Bounds.X, e.Bounds.Y + 3, e.Bounds.Width - 2, e.Bounds.Height - 6);
            using (var bg = new SolidBrush(Bg)) g.FillRectangle(bg, e.Bounds);
            bool active = r.State == Launcher.MapState.Downloading;
            using (var b = new SolidBrush(active ? Color.FromArgb(30, 38, 26) : Card)) FillRound(g, b, rc, 10);
            if (active) using (var p = new Pen(Color.FromArgb(90, 163, 230, 53))) DrawRound(g, p, rc, 10);

            // per-map progress under an active row
            if (active && r.Bytes > 0)
            {
                int pw = (int)((rc.Width - 24) * Math.Min(1.0, (double)r.BytesDone / r.Bytes));
                using (var b = new SolidBrush(Card2)) g.FillRectangle(b, rc.X + 12, rc.Bottom - 6, rc.Width - 24, 3);
                using (var b = new SolidBrush(Lime)) g.FillRectangle(b, rc.X + 12, rc.Bottom - 6, Math.Max(0, pw), 3);
            }

            int x = rc.X + 16;
            var nameSize = TextRenderer.MeasureText(r.Name, owner.fRowName);
            TextRenderer.DrawText(g, r.Name, owner.fRowName, new Point(x, rc.Y + 10), Text1, TextFormatFlags.NoPadding);
            if (r.Name != r.Code)
                TextRenderer.DrawText(g, r.Code, owner.fRowCode, new Point(x + nameSize.Width + 10, rc.Y + 13), Text3, TextFormatFlags.NoPadding);

            string pill; Color pc, pt;
            switch (r.State)
            {
                case Launcher.MapState.Ready: pill = "✓  Up to date"; pc = Color.FromArgb(24, 40, 30); pt = Color.FromArgb(110, 200, 140); break;
                case Launcher.MapState.Done: pill = "✓  Downloaded"; pc = LimeDark; pt = Lime; break;
                case Launcher.MapState.Downloading: pill = string.Format("{0:0}%  ·  {1}", r.Bytes > 0 ? 100.0 * r.BytesDone / r.Bytes : 0, Launcher.MB(r.Bytes)); pc = LimeDark; pt = Lime; break;
                case Launcher.MapState.Queued: pill = "Waiting  ·  " + Launcher.MB(r.Bytes); pc = Card2; pt = Text2; break;
                case Launcher.MapState.Failed: pill = "Stopped"; pc = Color.FromArgb(60, 24, 24); pt = Red; break;
                default: pill = "Checking..."; pc = Card2; pt = Text3; break;
            }
            var psz = TextRenderer.MeasureText(pill, owner.fSmall);
            var pr = new Rectangle(rc.Right - 16 - psz.Width - 20, rc.Y + (rc.Height - 24) / 2, psz.Width + 20, 24);
            using (var b = new SolidBrush(pc)) FillRound(g, b, pr, 12);
            TextRenderer.DrawText(g, pill, owner.fSmall, pr, pt, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    // ------------------------------------------------------------------ flat rounded button
    class FlatBtn : Control
    {
        readonly bool primary; bool hover, down;
        public FlatBtn(string text, bool primary)
        {
            Text = text; this.primary = primary;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
            BackColor = Bg; Cursor = Cursors.Hand;
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Cursor = Enabled ? Cursors.Hand : Cursors.Default; Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var bg = new SolidBrush(Bg)) g.FillRectangle(bg, ClientRectangle);
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            Color fill, text, border;
            if (!Enabled) { fill = Card; text = Text3; border = Line; }
            else if (primary) { fill = down ? Color.FromArgb(132, 204, 22) : hover ? Color.FromArgb(190, 242, 100) : Lime; text = Color.FromArgb(16, 32, 10); border = fill; }
            else { fill = down ? Card2 : hover ? Color.FromArgb(32, 40, 50) : Card; text = Text1; border = hover ? Color.FromArgb(77, 98, 119) : Line; }
            using (var b = new SolidBrush(fill)) FillRound(g, b, r, 10);
            using (var p = new Pen(border)) DrawRound(g, p, r, 10);
            TextRenderer.DrawText(g, Text, Font, r, text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }
}
