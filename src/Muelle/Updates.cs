//
//  Updates.cs
//  Muelle: a dock for Windows.
//
//  Copyright (C) 2026 Gabriel Castiglia. Licensed under the GNU GPL, version 2 only.
//  Date: November 11, 2026 (updates that install themselves: November 20, 2026)
//  SPDX-License-Identifier: GPL-2.0-only
//
//  This program is free software: you can redistribute it and/or modify it under the terms of
//  the GNU General Public License, version 2, as published by the Free Software Foundation.
//  It is distributed WITHOUT ANY WARRANTY. See the LICENSE file for details.
//

using System.Diagnostics;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using static Muelle.Loc;

namespace Muelle;

/// <summary>A release on GitHub: its version, its page, and where its setup, its hashes and the author's signature of
/// the hashes are (null if it lacks them). Without all three it can only be offered as a page.</summary>
internal sealed class Release
{
    public string Tag = "";
    public string Page = Updates.Page;
    public string SetupUrl, SumsUrl, SigUrl;
    /// <summary>muelle-setup.exe.sig: the author's signature of the setup's own bytes (from 2.6.2).</summary>
    public string SetupSigUrl;
    public bool CanInstall => SetupUrl != null && (SetupSigUrl != null || (SumsUrl != null && SigUrl != null));
}

/// <summary>
/// Updates that install themselves. Once a day (if the option is on) and on request (About Muelle…, "Check for updates"),
/// Muelle asks GitHub for its latest release. When it is newer, one question: update now, see what is new, or later.
/// Then everything happens alone: the setup is downloaded with the author's signature of it (muelle-setup.exe.sig,
/// ReleaseSignature.cs) and checked; a release made before that is checked through its SHA256SUMS.txt, which must
/// carry the author's signature (release.sig). A release without a valid signature is never installed, and a file
/// that does not validate is deleted and never run. Muelle notes how it was started and quits,
/// and the setup installs in silence, keeping the install options (it reads the language from the installed copy),
/// waits for this Muelle to be gone, closes any other copy that runs from the install folder, and starts Muelle again
/// with the same arguments. If something fails, Muelle keeps going (or comes back) and says what happened.
/// Nothing is sent but the requests themselves, with "Muelle/&lt;version&gt;" as the program name.
/// </summary>
internal static class Updates
{
    private const string Api = "https://api.github.com/repos/Gabriel-Castiglia/muelle/releases/latest";
    public const string Page = AboutWindow.Repository + "/releases/latest";
    /// <summary>The asset that is downloaded and run, and the list of hashes it is checked against.</summary>
    public const string SetupName = "muelle-setup.exe", SumsName = "SHA256SUMS.txt";

    /// <summary>Where the setup is downloaded and how Muelle was started is noted (%TEMP%\MuelleUpdate).</summary>
    public static string UpdateDir => Path.Combine(Path.GetTempPath(), "MuelleUpdate");
    private static string RelaunchFile => Path.Combine(UpdateDir, "relaunch.json");

    /// <summary>The running version, as major.minor.patch.</summary>
    public static Version Current
    {
        get
        {
            var v = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0, 0);
            return new Version(v.Major, v.Minor, Math.Max(0, v.Build));
        }
    }

    private static bool busy;

    /// <summary>Whether the last <see cref="CheckAsync"/> reached GitHub (the daily check counts only then).</summary>
    public static bool LastCheckReached { get; private set; }

    // ---------------- Pure functions (the same in every app of the author) ----------------
    internal static bool IsNewer(string tag, string mine) =>
        System.Version.TryParse(tag.TrimStart('v', 'V'), out var a) && System.Version.TryParse(mine, out var b) && a > b;

    /// <summary>The hash of one file in a SHA256SUMS.txt ("hash  name" or "hash *name" per line), or null.</summary>
    internal static string HashFor(string sums, string fileName)
    {
        foreach (var raw in sums.Split('\n'))
        {
            var line = raw.Trim();
            int sp = line.IndexOfAny(new[] { ' ', '\t' });
            if (sp != 64) continue;
            var name = line[sp..].Trim().TrimStart('*');
            if (string.Equals(name, fileName, StringComparison.OrdinalIgnoreCase)) return line[..64].ToLowerInvariant();
        }
        return null;
    }

    /// <summary>The release described by the JSON of GitHub's "latest release" answer.</summary>
    internal static Release Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var r = new Release { Tag = (root.GetProperty("tag_name").GetString() ?? "").TrimStart('v', 'V') };
        if (root.TryGetProperty("html_url", out var hu) && hu.GetString() is string page) r.Page = page;
        if (root.TryGetProperty("assets", out var assets))
            foreach (var a in assets.EnumerateArray())
            {
                var name = a.GetProperty("name").GetString() ?? "";
                var url = a.GetProperty("browser_download_url").GetString();
                if (name.Equals(SetupName, StringComparison.OrdinalIgnoreCase)) r.SetupUrl = url;
                else if (name.Equals(SetupName + ".sig", StringComparison.OrdinalIgnoreCase)) r.SetupSigUrl = url;
                else if (name.Equals(SumsName, StringComparison.OrdinalIgnoreCase)) r.SumsUrl = url;
                else if (name.Equals(ReleaseSignature.AssetName, StringComparison.OrdinalIgnoreCase)) r.SigUrl = url;
            }
        return r;
    }

    // ---------------- Checking ----------------
    private static HttpClient NewHttp(TimeSpan timeout)
    {
        // Answers read whole (the release JSON, the hashes, the signature) are small; a larger one is refused. The
        // setup itself is streamed to disk (HttpCompletionOption.ResponseHeadersRead), where this limit does not apply.
        var http = new HttpClient { Timeout = timeout, MaxResponseContentBufferSize = 4 * 1024 * 1024 };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("Muelle/" + Current);
        return http;
    }

    /// <summary>The latest release; throws if GitHub cannot be reached.</summary>
    public static async Task<Release> LatestAsync()
    {
        using var http = NewHttp(TimeSpan.FromSeconds(15));
        http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return Parse(await http.GetStringAsync(Api));
    }

    /// <summary>
    /// Asks GitHub and, if there is a newer version, asks the user what to do (<see cref="UpdateWindow"/>). Returns the
    /// text for a status line (About Muelle…): up to date, a newer version, or GitHub could not be reached.
    /// </summary>
    public static async Task<string> CheckAsync(DockManager manager)
    {
        if (busy) return tr("Ya se está actualizando.", "An update is already under way.", "既に更新中です。");
        LastCheckReached = false;
        try
        {
            var latest = await LatestAsync();
            LastCheckReached = true;
            if (!IsNewer(latest.Tag, Current.ToString()))
                return tr($"Tienes la última versión ({Current}).", $"You have the latest version ({Current}).", $"最新バージョン ({Current}) を使用しています。");
            UpdateWindow.Ask(manager, latest);
            return tr($"Ya está disponible la versión {latest.Tag}.", $"Version {latest.Tag} is out.", $"バージョン {latest.Tag} が公開されています。");
        }
        catch (Exception ex)
        {
            Program.Log("Could not check for a new version: " + ex.Message);
            return tr("No se pudo consultar GitHub.", "GitHub could not be reached.", "GitHub に接続できませんでした。");
        }
    }

    /// <summary>
    /// The install folder of Muelle (HKLM\Software\Muelle\InstallFolder) when the running copy is the installed one;
    /// null for a copy run from elsewhere, which the setup would not replace.
    /// </summary>
    public static string InstalledFolder()
    {
        try
        {
            using var key = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64).OpenSubKey(@"Software\Muelle");
            if (key?.GetValue("InstallFolder") is not string folder || folder.Length == 0) return null;
            string mine = Path.GetDirectoryName(Environment.ProcessPath) ?? "";
            return string.Equals(Path.GetFullPath(folder).TrimEnd('\\'), Path.GetFullPath(mine).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)
                ? folder : null;
        }
        catch { return null; }
    }

    // ---------------- Installing ----------------
    /// <summary>The checked setup, open for reading only until Muelle exits (see <see cref="InstallAsync"/>).</summary>
    private static FileStream heldSetup;

    /// <summary>
    /// Downloads and checks the setup, then hands over to it and quits. <paramref name="progress"/> receives texts to
    /// show while it works. Throws (with a message for the user) if anything fails before the setup starts.
    /// </summary>
    public static async Task InstallAsync(DockManager manager, Release release, Action<string> progress)
    {
        if (busy) return;
        busy = true;
        var file = Path.Combine(UpdateDir, SetupName);
        bool started = false;
        FileStream held = null;
        try
        {
            Directory.CreateDirectory(UpdateDir);
            using (var http = NewHttp(TimeSpan.FromMinutes(15)))
            {
                progress(tr("Comprobando la versión nueva…", "Checking the new version…", "新しいバージョンを確認しています…"));
                // The author's signature first (ReleaseSignature.cs): without a valid one nothing is run, so a release
                // put on the page by someone else never installs itself. The setup's own signature when the release
                // has it; else the signed hashes of an earlier release, checked before the download.
                string badSignature = tr("La firma del release no es válida: no se instaló nada. Se puede descargar manualmente desde su página.",
                                         "The release's signature is not valid: nothing was installed. It can be downloaded by hand from its page.",
                                         "リリースの署名が無効なため、何もインストールしませんでした。ページから手動でダウンロードできます。");
                string setupSignature = null, expected = null;
                if (release.SetupSigUrl != null) setupSignature = await http.GetStringAsync(release.SetupSigUrl);
                else
                {
                    var signature = await http.GetStringAsync(release.SigUrl);
                    var sums = await http.GetByteArrayAsync(release.SumsUrl);
                    if (!ReleaseSignature.Valid(sums, signature)) throw new InvalidOperationException(badSignature);
                    expected = HashFor(System.Text.Encoding.UTF8.GetString(sums), SetupName)
                               ?? throw new InvalidOperationException(tr($"El release no tiene el hash de {SetupName}.", $"The release has no hash for {SetupName}.", $"リリースに {SetupName} のハッシュがありません。"));
                }
                using (var resp = await http.GetAsync(release.SetupUrl, HttpCompletionOption.ResponseHeadersRead))
                {
                    resp.EnsureSuccessStatusCode();
                    long total = resp.Content.Headers.ContentLength ?? -1, done = 0;
                    await using var input = await resp.Content.ReadAsStreamAsync();
                    await using var output = new FileStream(file, FileMode.Create, FileAccess.Write, FileShare.None);
                    var buf = new byte[81920];
                    int n, lastPct = -2;
                    while ((n = await input.ReadAsync(buf)) > 0)
                    {
                        await output.WriteAsync(buf.AsMemory(0, n));
                        done += n;
                        int pct = total > 0 ? (int)(done * 100 / total) : -1;
                        if (pct != lastPct)
                        {
                            lastPct = pct;
                            string amount = pct >= 0 ? pct + " %" : (done >> 20) + " MB";
                            progress(tr($"Descargando Muelle {release.Tag}… {amount}", $"Downloading Muelle {release.Tag}… {amount}", $"Muelle {release.Tag} をダウンロードしています… {amount}"));
                        }
                    }
                }
                // From the check of the hash until the setup has started, the file stays open for reading only:
                // nobody can write, replace, rename or delete it in between, so what runs is what was checked.
                held = Hold(file);
                if (setupSignature != null)
                {
                    if (!await SignedAsync(held, setupSignature)) throw new InvalidOperationException(badSignature);
                }
                else if (!await MatchesAsync(held, expected))
                    throw new InvalidOperationException(tr("El instalador descargado no coincide con su hash: se borró sin ejecutarlo.",
                                                           "The downloaded setup does not match its hash: it was deleted without running it.", "ダウンロードしたセットアップがハッシュと一致しません。実行せずに削除しました。"));
            }

            // How Muelle was started, so it comes back the same way; then the setup takes over.
            progress(tr("Instalando… Muelle se va a cerrar y volver a abrir.", "Installing… Muelle will close and open again.", "インストールしています… Muelle はいったん閉じて再び開きます。"));
            WriteRelaunch(RelaunchFile, Environment.GetCommandLineArgs().Skip(1));
            var psi = new ProcessStartInfo(file) { UseShellExecute = true, WorkingDirectory = UpdateDir };
            foreach (var a in SetupArguments(Environment.ProcessId)) psi.ArgumentList.Add(a);
            Process.Start(psi)?.Dispose();
            started = true;
            // Never closed by hand: it stays open while the setup starts and closes when this process ends, just after.
            heldSetup = held;
            manager.Exit();
        }
        catch (Exception ex)
        {
            busy = false;
            held?.Dispose();
            // A download cut short (or a setup that never started) is not left behind; it would never be run anyway.
            if (!started) try { File.Delete(file); } catch { }
            Program.Log("The update could not be installed: " + ex.Message);
            throw;
        }
    }

    /// <summary>
    /// The silent command line of the setup: no window, no restart, wait for this process to end before touching
    /// any file, then start Muelle again (see installer\SetupUI\SetupApplication.cs).
    /// </summary>
    internal static string[] SetupArguments(int pid) => new[] { "/quiet", "/norestart", "/muellewaitpid=" + pid, "/muellerelaunch=1" };

    /// <summary>true if the file has the expected SHA-256; if it does not, it is deleted.</summary>
    internal static async Task<bool> VerifyAsync(string file, string expected)
    {
        bool same;
        await using (var fs = Hold(file)) same = await MatchesAsync(fs, expected);
        if (same) return true;
        try { File.Delete(file); } catch { }
        return false;
    }

    /// <summary>Opens a file for reading only, letting others read it (and run it) but not write, rename or delete it.</summary>
    internal static FileStream Hold(string file) => new(file, FileMode.Open, FileAccess.Read, FileShare.Read);

    /// <summary>Whether an open file carries the author's signature (read from its start; the stream stays open).</summary>
    private static async Task<bool> SignedAsync(FileStream fs, string signature)
    {
        fs.Position = 0;
        using var copy = new MemoryStream();
        await fs.CopyToAsync(copy);
        return ReleaseSignature.Valid(copy.ToArray(), signature);
    }

    /// <summary>Whether an open file has the expected SHA-256 (read from its start; the stream stays open).</summary>
    private static async Task<bool> MatchesAsync(FileStream fs, string expected)
    {
        fs.Position = 0;
        return Convert.ToHexString(await SHA256.HashDataAsync(fs)).ToLowerInvariant() == expected;
    }

    // ---------------- Coming back ----------------
    /// <summary>Notes the arguments Muelle was started with (without the ones the update itself adds).</summary>
    internal static void WriteRelaunch(string file, IEnumerable<string> args)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, JsonSerializer.Serialize(args.Where(a => !IsUpdateArg(a)).ToList()));
    }

    /// <summary>Reads (and deletes) the arguments noted before the update; empty if there are none.</summary>
    internal static List<string> ReadRelaunch(string file)
    {
        try
        {
            if (!File.Exists(file)) return new();
            var args = JsonSerializer.Deserialize<List<string>>(File.ReadAllText(file)) ?? new();
            File.Delete(file);
            return args;
        }
        catch { return new(); }
    }

    /// <summary>
    /// After an update that installed, the downloaded setup is no longer needed: its folder is deleted a minute later
    /// (the setup that started this Muelle may still be finishing). Nothing is said if it cannot be deleted.
    /// </summary>
    private static void ForgetDownload()
    {
        string dir = UpdateDir;
        Task.Run(async () =>
        {
            await Task.Delay(TimeSpan.FromMinutes(1));
            try { if (!busy && Directory.Exists(dir)) Directory.Delete(dir, true); }
            catch (Exception ex) { Program.Log("Could not delete the downloaded update: " + ex.Message); }
        });
    }

    private static bool IsUpdateArg(string a) => a == "--updated" || a.StartsWith("--update-failed", StringComparison.Ordinal);

    /// <summary>
    /// Started by the setup after an update ("--updated", or "--update-failed=&lt;code&gt;" if it did not install):
    /// the arguments Muelle had before, plus the ones given now. Anything else is returned as it is.
    /// </summary>
    public static string[] AfterUpdateArgs(string[] args, out bool updated, out string failure)
    {
        updated = args.Contains("--updated");
        failure = args.FirstOrDefault(a => a.StartsWith("--update-failed", StringComparison.Ordinal));
        if (!updated && failure == null) return args;
        busy = false;
        var before = ReadRelaunch(RelaunchFile);
        if (updated) ForgetDownload();
        return before.Concat(args.Where(a => !IsUpdateArg(a) && !before.Contains(a))).ToArray();
    }

    /// <summary>The message for a setup that did not install, from the code it ended with.</summary>
    public static string FailureText(string failure)
    {
        string code = failure.Contains('=') ? failure[(failure.IndexOf('=') + 1)..] : "";
        // 0x800704C7: the administrator permission was refused; 0x80070642: the setup was canceled.
        if (code.Equals("0x800704C7", StringComparison.OrdinalIgnoreCase) || code.Equals("0x80070642", StringComparison.OrdinalIgnoreCase))
            return tr("La actualización se canceló (no se dio el permiso de administrador). Muelle sigue en la versión " + Current + ".",
                      "The update was cancelled (the administrator permission was not given). Muelle stays at version " + Current + ".",
                      "更新はキャンセルされました (管理者の許可が得られませんでした)。Muelle はバージョン " + Current + " のままです。");
        return tr($"La actualización no se pudo instalar (código {code}). Muelle sigue en la versión {Current}; el detalle está en el registro de instalación, en %TEMP%.",
                  $"The update could not be installed (code {code}). Muelle stays at version {Current}; the details are in the setup log, in %TEMP%.", $"更新をインストールできませんでした (コード {code})。Muelle はバージョン {Current} のままです。詳細は %TEMP% のセットアップログにあります。");
    }
}

/// <summary>
/// The window that says a newer version is out, with the one question (update now, see what is new, later), and
/// that then shows the progress of the update.
/// </summary>
internal sealed class UpdateWindow : Window
{
    private static UpdateWindow open;
    private readonly DockManager manager;
    private readonly Release release;
    private TextBlock status;
    private StackPanel buttons;
    private bool working;

    /// <summary>Shows the question (only one at a time).</summary>
    public static void Ask(DockManager manager, Release release)
    {
        if (open != null) { open.Activate(); return; }
        open = new UpdateWindow(manager, release);
        open.Closed += (s, e) => open = null;
        open.Show();
        open.Activate();
    }

    /// <summary>After an update: a short note that Muelle now has the new version, or why it does not.</summary>
    public static void ShowResult(bool updated, string failure)
    {
        if (updated)
        {
            var w = new UpdateWindow(null, null) { done = true };
            w.Build();
            w.Show();
            var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(8) };
            timer.Tick += (s, e) => { timer.Stop(); w.Close(); };
            timer.Start();
        }
        else if (failure != null)
            MessageBox.Show(Updates.FailureText(failure), "Muelle", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private bool done;

    public UpdateWindow(DockManager manager, Release release)
    {
        this.manager = manager;
        this.release = release;
        Width = 460;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        FontSize = 13;
        Topmost = true;
        Theme.Attach(this);
        Build();
        // A change of language or of the accent colour (the icon in the header) rebuilds the content.
        Loc.Changed += Build;
        Theme.Changed += Build;
        Closed += (s, e) => { Loc.Changed -= Build; Theme.Changed -= Build; };
    }

    private void Build()
    {
        if (working) return;
        Title = "Muelle";
        var root = new StackPanel { Margin = new Thickness(24, 20, 24, 18) };
        var header = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        var icon = new Image { Width = 48, Height = 48, Margin = new Thickness(0, 0, 14, 0) };
        icon.Source = Theme.Icon(null, 256);
        RenderOptions.SetBitmapScalingMode(icon, BitmapScalingMode.HighQuality);
        header.Children.Add(icon);
        header.Children.Add(new TextBlock
        {
            Text = done ? tr($"Muelle se actualizó a la versión {Updates.Current}", $"Muelle was updated to version {Updates.Current}", $"Muelle をバージョン {Updates.Current} に更新しました")
                        : tr("Hay una versión nueva de Muelle", "A new version of Muelle is out", "Muelle の新しいバージョンが公開されています"),
            FontSize = 17, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap,
        });
        root.Children.Add(header);
        buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        if (done)
        {
            root.Children.Add(Text(tr("Lo que cambió está en la página del release, en GitHub.", "What changed is on the release page, on GitHub.", "変更内容は GitHub のリリースページにあります。")));
            buttons.Children.Add(Button(tr("Ver novedades", "What is new", "新機能を見る"), false, () => { Shell.Open(Updates.Page); Close(); }));
            buttons.Children.Add(Button(tr("Cerrar", "Close", "閉じる"), true, Close));
        }
        else
        {
            string tag = release?.Tag ?? "";
            bool auto = release != null && release.CanInstall && Updates.InstalledFolder() != null;
            root.Children.Add(Text(auto
                ? tr($"Muelle {tag} está en GitHub; tienes la {Updates.Current}. Se puede instalar ahora: se descarga, se comprueba, y Muelle se cierra y vuelve a abrir solo.",
                     $"Muelle {tag} is on GitHub; you have {Updates.Current}. It can be installed now: it is downloaded, checked, and Muelle closes and opens again by itself.", $"Muelle {tag} が GitHub で公開されています (現在は {Updates.Current})。今すぐインストールできます。ダウンロードと検証の後、Muelle は自動的に閉じて再び開きます。")
                : tr($"Muelle {tag} está en GitHub; tienes la {Updates.Current}. Esta copia no es la instalada, así que la versión nueva se descarga desde su página.",
                     $"Muelle {tag} is on GitHub; you have {Updates.Current}. This copy is not the installed one, so the new version is downloaded from its page.", $"Muelle {tag} が GitHub で公開されています (現在は {Updates.Current})。このコピーはインストール版ではないため、新しいバージョンはリリースページからダウンロードします。")));
            status = Text("");
            status.Visibility = Visibility.Collapsed;
            status.SetResourceReference(TextBlock.ForegroundProperty, "Mu.TextMuted");
            root.Children.Add(status);
            buttons.Children.Add(Button(tr("Más tarde", "Later", "後で"), false, Close, cancel: true));
            buttons.Children.Add(Button(tr("Ver novedades", "What is new", "新機能を見る"), false, () => { Shell.Open(release?.Page ?? Updates.Page); Close(); }));
            if (auto) buttons.Children.Add(Button(tr("Actualizar ahora", "Update now", "今すぐ更新"), true, Install));
        }
        root.Children.Add(buttons);
        Content = root;
    }

    private async void Install()
    {
        working = true;
        buttons.IsEnabled = false;
        status.Visibility = Visibility.Visible;
        try
        {
            await Updates.InstallAsync(manager, release, text => status.Text = text);
        }
        catch (Exception ex)
        {
            working = false;
            buttons.IsEnabled = true;
            status.Text = tr("No se pudo actualizar: ", "Could not update: ", "更新できませんでした: ") + ex.Message;
            // The window may have been closed while the update was under way: the message is shown without it.
            if (IsVisible) MessageBox.Show(this, status.Text, "Muelle", MessageBoxButton.OK, MessageBoxImage.Warning);
            else MessageBox.Show(status.Text, "Muelle", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private static TextBlock Text(string text) => new() { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 14) };

    private static Button Button(string text, bool isDefault, Action onClick, bool cancel = false)
    {
        var b = new Button { Content = text, IsDefault = isDefault, IsCancel = cancel, Margin = new Thickness(8, 0, 0, 0) };
        b.Click += (s, e) => onClick();
        return b;
    }
}
