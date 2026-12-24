using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using System.Windows.Forms;

// Poco Launcher 1.2.0. Targets the .NET Framework compiler shipped with Windows.
public sealed class PocoLauncher : Form
{
    const string LauncherVersion = "1.2.0";
    readonly string root = AppDomain.CurrentDomain.BaseDirectory;
    readonly string data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PocoDePan");
    readonly JavaScriptSerializer json = new JavaScriptSerializer();
    readonly TextBox repo = new TextBox(), appName = new TextBox(), appPath = new TextBox();
    readonly Label status = new Label(), installedVersion = new Label();
    readonly TextBox activity = new TextBox();
    readonly Button start = new Button(), check = new Button(), save = new Button();
    readonly Button spotify = new Button(), browse = new Button(), savePath = new Button(), refresh = new Button();
    readonly Timer logTimer = new Timer();
    readonly object logLock = new object();
    Process poco;
    bool busy, initialized;
    string Config { get { return Path.Combine(root, ".poco-update.json"); } }
    string Python { get { return Path.Combine(root, @".venv\Scripts\python.exe"); } }
    string RuntimeLog { get { return Path.Combine(root, "poco-runtime.log"); } }
    string AppPaths { get { return Path.Combine(data, "app_paths.json"); } }

    static readonly Color Ink = Color.FromArgb(49, 47, 43);
    static readonly Color Muted = Color.FromArgb(112, 105, 95);
    static readonly Color Paper = Color.FromArgb(250, 247, 241);
    static readonly Color Tan = Color.FromArgb(235, 217, 188);
    static readonly Color Accent = Color.FromArgb(121, 82, 47);
    static readonly Color Green = Color.FromArgb(52, 126, 90);

    public PocoLauncher()
    {
        Text = "Poco de Pan"; ClientSize = new Size(760, 560);
        MinimumSize = new Size(700, 520); StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
        BackColor = Paper; Font = new Font("Segoe UI", 9F); ForeColor = Ink;
        BuildUi();
        Shown += async delegate {
            if (initialized) return; initialized = true;
            LoadRepo(); LoadAppPath(); RefreshLog();
            logTimer.Interval = 1200; logTimer.Tick += delegate { RefreshLog(); }; logTimer.Start();
            if (!String.IsNullOrEmpty(repo.Text)) await OpenPoco();
            else SetStatus("Add your GitHub repository, then choose Open Poco.", false);
        };
        FormClosed += delegate { logTimer.Stop(); };
    }

    void BuildUi()
    {
        var header = new Panel { Dock = DockStyle.Top, Height = 112, BackColor = Color.FromArgb(31, 35, 40) };
        var logo = new Label { Text = "◉", Font = new Font("Segoe UI Symbol", 24F, FontStyle.Bold), ForeColor = Color.FromArgb(233, 203, 157),
            Location = new Point(22, 20), Size = new Size(50, 48), TextAlign = ContentAlignment.MiddleCenter };
        var title = new Label { Text = "Poco de Pan", Font = new Font("Segoe UI", 20F, FontStyle.Bold), ForeColor = Color.White,
            Location = new Point(82, 19), Size = new Size(300, 34) };
        var subtitle = new Label { Text = "Your local desktop assistant", Font = new Font("Segoe UI", 9F), ForeColor = Color.FromArgb(191, 195, 198),
            Location = new Point(84, 57), Size = new Size(300, 22) };
        var version = new Label { Text = "LAUNCHER  V" + LauncherVersion, Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            ForeColor = Color.FromArgb(245, 229, 205), BackColor = Color.FromArgb(65, 70, 74), TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(574, 28), Size = new Size(154, 32) };
        header.Controls.AddRange(new Control[] { logo, title, subtitle, version });

        var tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(14, 7), Appearance = TabAppearance.Normal };
        var home = new TabPage("  Home  ") { BackColor = Paper, Padding = new Padding(18) };
        var setup = new TabPage("  Setup  ") { BackColor = Paper, Padding = new Padding(18) };
        var logPage = new TabPage("  Activity log  ") { BackColor = Paper, Padding = new Padding(18) };
        tabs.TabPages.Add(home); tabs.TabPages.Add(setup); tabs.TabPages.Add(logPage);

        var card = Card(710, 275);
        var repoTitle = Heading("GitHub update source", 20, 18, 300);
        var repoHint = Caption("Public repository in the form username/PocoDePan", 20, 50, 600);
        repo.SetBounds(20, 79, 525, 34); StyleInput(repo);
        save.Text = "Save"; PlaceButton(save, 560, 78, 112, 36, false);
        installedVersion.Text = "Assistant version  •  unknown until first update check";
        installedVersion.SetBounds(20, 125, 650, 22); installedVersion.ForeColor = Muted;
        start.Text = "Open Poco"; PlaceButton(start, 20, 166, 150, 42, true);
        check.Text = "Check for updates"; PlaceButton(check, 184, 166, 174, 42, false);
        spotify.Text = "Spotify setup"; PlaceButton(spotify, 372, 166, 150, 42, false);
        var openLog = new Button { Text = "View log  →", FlatStyle = FlatStyle.Flat, ForeColor = Accent, BackColor = Paper,
            Location = new Point(20, 224), Size = new Size(130, 28), TextAlign = ContentAlignment.MiddleLeft };
        openLog.FlatAppearance.BorderSize = 0;
        status.Text = "Ready"; status.Location = new Point(175, 229); status.Size = new Size(495, 26); status.ForeColor = Muted;
        card.Controls.AddRange(new Control[] { repoTitle, repoHint, repo, save, installedVersion, start, check, spotify, openLog, status });
        home.Controls.Add(card);
        var privacy = Caption("Poco runs locally. The launcher checks GitHub only when you open Poco or press Check for updates.", 4, 295, 690);
        home.Controls.Add(privacy);
        openLog.Click += delegate { tabs.SelectedTab = logPage; };

        var appCard = Card(710, 205);
        appCard.Controls.Add(Heading("App locations", 20, 18, 300));
        appCard.Controls.Add(Caption("If Poco cannot find an installed app, save its exact Windows app name and .exe path here.", 20, 50, 650));
        appName.SetBounds(20, 90, 190, 34); appName.Text = "Blender"; StyleInput(appName);
        appPath.SetBounds(224, 90, 378, 34); StyleInput(appPath);
        browse.Text = "Browse…"; PlaceButton(browse, 612, 89, 78, 36, false);
        savePath.Text = "Save app path"; PlaceButton(savePath, 20, 143, 140, 38, true);
        var pathNote = Caption("The path is stored on this PC in your Poco data folder. It is not sent to GitHub.", 178, 151, 510);
        appCard.Controls.AddRange(new Control[] { appName, appPath, browse, savePath, pathNote });
        setup.Controls.Add(appCard);
        var spotifyCard = Card(710, 120);
        spotifyCard.Controls.Add(Heading("Spotify", 20, 18, 220));
        spotifyCard.Controls.Add(Caption("Open the bundled Spotify setup helper to connect your own account. It will ask for your Client ID and open the authorization page.", 20, 52, 650));
        var spotifySetup2 = new Button { Text = "Open Spotify setup", FlatStyle = FlatStyle.Flat, ForeColor = Accent, BackColor = Paper,
            Location = new Point(20, 83), Size = new Size(150, 28), TextAlign = ContentAlignment.MiddleLeft };
        spotifySetup2.FlatAppearance.BorderSize = 0; spotifySetup2.Click += delegate { OpenSpotifySetup(); };
        spotifyCard.Controls.Add(spotifySetup2); setup.Controls.Add(spotifyCard); spotifyCard.Location = new Point(18, 245);

        activity.Multiline = true; activity.ReadOnly = true; activity.WordWrap = false; activity.ScrollBars = ScrollBars.Both;
        activity.BackColor = Color.FromArgb(32, 35, 38); activity.ForeColor = Color.FromArgb(228, 231, 226);
        activity.Font = new Font("Consolas", 9F); activity.BorderStyle = BorderStyle.None;
        activity.Dock = DockStyle.Fill;
        var logHeader = new Panel { Dock = DockStyle.Top, Height = 55, BackColor = Paper };
        logHeader.Controls.Add(Heading("Recent activity", 2, 3, 270));
        logHeader.Controls.Add(Caption("Task time, update checks and errors. No screenshots or passwords are recorded.", 2, 31, 600));
        refresh.Text = "Refresh"; PlaceButton(refresh, 590, 7, 90, 34, false); refresh.Click += delegate { RefreshLog(); };
        var logPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12), BackColor = Color.FromArgb(32, 35, 38) };
        logPanel.Controls.Add(activity); logPage.Controls.Add(logPanel); logPage.Controls.Add(logHeader);

        Controls.Add(tabs); Controls.Add(header);
        save.Click += delegate { SaveRepo(); };
        start.Click += async delegate { await OpenPoco(); };
        check.Click += async delegate { await ManualCheck(); };
        spotify.Click += delegate { OpenSpotifySetup(); };
        browse.Click += delegate { BrowseApp(); };
        savePath.Click += delegate { SaveAppPath(); };
    }

    Panel Card(int width, int height)
    {
        return new Panel { Size = new Size(width, height), Location = new Point(18, 15), BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle };
    }
    Label Heading(string text, int x, int y, int width)
    {
        return new Label { Text = text, Font = new Font("Segoe UI", 12F, FontStyle.Bold), ForeColor = Ink, Location = new Point(x, y), Size = new Size(width, 26) };
    }
    Label Caption(string text, int x, int y, int width)
    {
        return new Label { Text = text, Font = new Font("Segoe UI", 8.5F), ForeColor = Muted, Location = new Point(x, y), Size = new Size(width, 34) };
    }
    void StyleInput(TextBox box)
    {
        box.BorderStyle = BorderStyle.FixedSingle; box.BackColor = Color.White; box.ForeColor = Ink;
        box.Font = new Font("Segoe UI", 9.5F); box.Padding = new Padding(5);
    }
    void PlaceButton(Button button, int x, int y, int width, int height, bool primary)
    {
        button.SetBounds(x, y, width, height); button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = primary ? 0 : 1;
        button.FlatAppearance.BorderColor = Color.FromArgb(214, 203, 188);
        button.BackColor = primary ? Accent : Color.White; button.ForeColor = primary ? Color.White : Ink;
        button.Font = new Font("Segoe UI", 9F, FontStyle.Bold); button.Cursor = Cursors.Hand;
    }
    void SetStatus(string text, bool error)
    {
        status.Text = text; status.ForeColor = error ? Color.FromArgb(174, 61, 55) : Muted;
        LogLine((error ? "ERROR " : "INFO  ") + text);
    }
    void LogLine(string line)
    {
        if (String.IsNullOrWhiteSpace(line)) return;
        try { lock (logLock) File.AppendAllText(RuntimeLog, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + "  " + line.Trim() + Environment.NewLine); }
        catch { }
    }
    void RefreshLog()
    {
        try {
            var files = new List<string>();
            if (File.Exists(RuntimeLog)) files.AddRange(File.ReadAllLines(RuntimeLog));
            string appLog = Path.Combine(data, "logs", "activity.log");
            if (File.Exists(appLog)) files.AddRange(File.ReadAllLines(appLog));
            if (files.Count == 0) files.Add("No activity yet. Start Poco to see task timing and errors here.");
            int first = Math.Max(0, files.Count - 250);
            string text = String.Join(Environment.NewLine, files.GetRange(first, files.Count - first).ToArray());
            if (activity.Text != text) { activity.Text = text; activity.SelectionStart = activity.TextLength; activity.ScrollToCaret(); }
        } catch (Exception ex) { activity.Text = "Could not read log: " + ex.Message; }
    }
    Dictionary<string, object> ReadConfig()
    {
        if (!File.Exists(Config)) return new Dictionary<string, object>();
        return json.Deserialize<Dictionary<string, object>>(File.ReadAllText(Config)) ?? new Dictionary<string, object>();
    }
    void LoadRepo()
    {
        try {
            var cfg = ReadConfig();
            if (cfg.ContainsKey("repo")) repo.Text = Convert.ToString(cfg["repo"]);
            if (cfg.ContainsKey("tag")) installedVersion.Text = "Assistant version  •  " + Convert.ToString(cfg["tag"]);
        } catch (Exception ex) { SetStatus("Could not load launcher settings: " + ex.Message, true); }
    }
    bool SaveRepo()
    {
        string value = repo.Text.Trim();
        if (!Regex.IsMatch(value, @"^[A-Za-z0-9][A-Za-z0-9-]{0,38}/[A-Za-z0-9_.-]+$") || value.EndsWith("/.") || value.EndsWith("/.."))
        { SetStatus("Enter username/PocoDePan, without https://.", true); return false; }
        try {
            var cfg = ReadConfig();
            if (!cfg.ContainsKey("repo") || Convert.ToString(cfg["repo"]) != value) cfg["tag"] = "0.0.0";
            cfg["repo"] = value; File.WriteAllText(Config, json.Serialize(cfg));
            SetStatus("Repository saved.", false); return true;
        } catch (Exception ex) { SetStatus("Could not save repository: " + ex.Message, true); return false; }
    }
    void LoadAppPath()
    {
        try {
            if (!File.Exists(AppPaths)) return;
            var map = json.Deserialize<Dictionary<string, string>>(File.ReadAllText(AppPaths));
            string name = appName.Text.Trim();
            if (map != null && map.ContainsKey(name)) appPath.Text = map[name];
        } catch (Exception ex) { LogLine("ERROR Could not load app paths: " + ex.Message); }
    }
    void BrowseApp()
    {
        using (var dialog = new OpenFileDialog()) {
            dialog.Title = "Choose the application executable"; dialog.Filter = "Windows programs (*.exe)|*.exe";
            dialog.CheckFileExists = true; dialog.Multiselect = false;
            if (dialog.ShowDialog(this) == DialogResult.OK) {
                appPath.Text = dialog.FileName;
                if (String.IsNullOrWhiteSpace(appName.Text)) appName.Text = Path.GetFileNameWithoutExtension(dialog.FileName);
            }
        }
    }
    void SaveAppPath()
    {
        string name = appName.Text.Trim(), path = appPath.Text.Trim();
        if (name.Length < 1 || name.Length > 80 || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) { SetStatus("Enter a short app name, like Blender.", true); return; }
        try {
            path = Path.GetFullPath(path);
            if (!path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || !File.Exists(path)) { SetStatus("Choose an existing .exe file.", true); return; }
            Directory.CreateDirectory(data);
            Dictionary<string, string> map = File.Exists(AppPaths) ? json.Deserialize<Dictionary<string, string>>(File.ReadAllText(AppPaths)) : null;
            if (map == null) map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            map[name] = path; File.WriteAllText(AppPaths, json.Serialize(map));
            LogLine("INFO  Saved local app path for " + name + "."); SetStatus("Saved path for " + name + ". Restart Poco to use it.", false);
        } catch (Exception ex) { SetStatus("Could not save app path: " + ex.Message, true); }
    }
    void OpenSpotifySetup()
    {
        string setup = Path.Combine(root, "Spotify_Setup.cmd");
        if (!File.Exists(setup)) { SetStatus("Spotify_Setup.cmd is missing beside the launcher.", true); return; }
        try {
            Process.Start(new ProcessStartInfo(setup) { WorkingDirectory = root, UseShellExecute = true });
            SetStatus("Spotify setup opened in its own window.", false);
        } catch (Exception ex) { SetStatus("Spotify setup could not start: " + ex.Message, true); }
    }
    void SetBusy(bool value)
    {
        busy = value; start.Enabled = !value; check.Enabled = !value; save.Enabled = !value; repo.Enabled = !value;
        start.Text = value ? "Working…" : "Open Poco";
    }
    async Task<Tuple<int, string>> UpdateCommand(string mode)
    {
        if (!File.Exists(Python)) return Tuple.Create(1, "Missing .venv\\Scripts\\python.exe.");
        var psi = new ProcessStartInfo(Python, "-u \"poco_updater.py\" " + mode);
        psi.WorkingDirectory = root; psi.UseShellExecute = false; psi.CreateNoWindow = true;
        psi.RedirectStandardOutput = true; psi.RedirectStandardError = true;
        using (var p = new Process()) {
            p.StartInfo = psi;
            try {
                var watch = Stopwatch.StartNew(); p.Start();
                Task<string> output = p.StandardOutput.ReadToEndAsync(); Task<string> error = p.StandardError.ReadToEndAsync();
                var exited = new TaskCompletionSource<int>(); p.EnableRaisingEvents = true;
                p.Exited += delegate { try { exited.TrySetResult(p.ExitCode); } catch { } };
                if (p.HasExited) exited.TrySetResult(p.ExitCode);
                if (await Task.WhenAny(exited.Task, Task.Delay(30000)) != exited.Task) {
                    try { p.Kill(); } catch { }
                    watch.Stop(); LogLine("ERROR Update check timed out after " + watch.ElapsedMilliseconds + " ms.");
                    return Tuple.Create(1, "Update check timed out after 30 seconds.");
                }
                string text = ((await output) + " " + (await error)).Trim(); watch.Stop();
                LogLine("INFO  Update check finished in " + watch.ElapsedMilliseconds + " ms; exit " + await exited.Task + ".");
                return Tuple.Create(await exited.Task, text);
            } catch (Exception ex) { LogLine("ERROR Update check: " + ex.Message); return Tuple.Create(1, ex.Message); }
        }
    }
    bool PocoRunning { get { try { return poco != null && !poco.HasExited; } catch { return false; } } }
    async Task OpenPoco()
    {
        if (busy) return;
        if (PocoRunning) { SetStatus("Poco is already running.", false); return; }
        if (!SaveRepo()) return;
        SetBusy(true); var watch = Stopwatch.StartNew(); string oldConfig = File.Exists(Config) ? File.ReadAllText(Config) : "";
        try {
            SetStatus("Checking for updates…", false);
            var result = await UpdateCommand("--update-only");
            if (!File.Exists(Path.Combine(root, "poco_start.py"))) { SetStatus("Poco could not start: poco_start.py is missing.", true); return; }
            var psi = new ProcessStartInfo(Python, "-u \"poco_start.py\"");
            psi.WorkingDirectory = root; psi.UseShellExecute = false; psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true; psi.RedirectStandardError = true;
            poco = new Process(); poco.StartInfo = psi;
            poco.OutputDataReceived += delegate(object sender, DataReceivedEventArgs e) { LogLine(e.Data); };
            poco.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs e) { if (e.Data != null) LogLine("ERROR " + e.Data); };
            poco.Start(); poco.BeginOutputReadLine(); poco.BeginErrorReadLine(); watch.Stop();
            installedVersion.Text = ReadInstalledVersion();
            SetStatus("Poco is open. Startup took " + watch.ElapsedMilliseconds + " ms.", result.Item1 != 0);
            LogLine("INFO  Poco startup completed in " + watch.ElapsedMilliseconds + " ms.");
            if (result.Item2.Contains("Installed Poco")) {
                var current = poco; await Task.Delay(5000);
                if (current.HasExited && current.ExitCode != 0) {
                    string backup = Path.Combine(root, "poco_start.previous.py");
                    if (File.Exists(backup)) { File.Copy(backup, Path.Combine(root, "poco_start.py"), true); if (oldConfig.Length > 0) File.WriteAllText(Config, oldConfig); SetStatus("New version did not start. Previous version restored.", true); }
                }
            }
        } catch (Exception ex) { SetStatus("Poco failed to start: " + ex.Message, true); }
        finally { SetBusy(false); }
    }
    string ReadInstalledVersion()
    {
        try { var cfg = ReadConfig(); return "Assistant version  •  " + (cfg.ContainsKey("tag") ? Convert.ToString(cfg["tag"]) : "local"); }
        catch { return "Assistant version  •  unknown"; }
    }
    async Task ManualCheck()
    {
        if (busy || !SaveRepo()) return;
        SetBusy(true); SetStatus("Checking GitHub for an update…", false);
        try {
            var result = await UpdateCommand("--check-only");
            SetStatus(String.IsNullOrWhiteSpace(result.Item2) ? "No update details returned." : result.Item2, result.Item1 != 0 && result.Item1 != 10);
            if (result.Item1 == 10) SetStatus(result.Item2 + " Close Poco, then click Open Poco to install.", false);
            installedVersion.Text = ReadInstalledVersion();
        } catch (Exception ex) { SetStatus("Update check failed: " + ex.Message, true); }
        finally { SetBusy(false); }
    }
    [STAThread] public static void Main()
    {
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new PocoLauncher());
    }
}
