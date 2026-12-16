//
//  Shell.cs
//  Muelle: a dock for Windows.
//
//  Copyright (C) 2026 Gabriel Castiglia. Licensed under the GNU GPL, version 2 only.
//  Date: November 6, 2026
//  SPDX-License-Identifier: GPL-2.0-only
//
//  This program is free software: you can redistribute it and/or modify it under the terms of
//  the GNU General Public License, version 2, as published by the Free Software Foundation.
//  It is distributed WITHOUT ANY WARRANTY. See the LICENSE file for details.
//

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Muelle;

/// <summary>High-resolution icons and shortcut (.lnk) target resolution.</summary>
internal static class Shell
{
    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItemImageFactory
    {
        [PreserveSig] int GetImage(SIZE size, int flags, out IntPtr phbm);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SIZE { public int cx, cy; }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
    private static extern int SHCreateItemFromParsingName(string path, IntPtr pbc, ref Guid riid, out IntPtr ppv);

    [StructLayout(LayoutKind.Sequential)]
    private struct BITMAP { public int bmType, bmWidth, bmHeight, bmWidthBytes; public ushort bmPlanes, bmBitsPixel; public IntPtr bmBits; }

    [StructLayout(LayoutKind.Sequential)]
    private struct BITMAPINFO
    {
        public int biSize, biWidth, biHeight;
        public short biPlanes, biBitCount;
        public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant;
        public uint c0, c1, c2, c3; // room for color masks
    }

    [DllImport("gdi32.dll")] private static extern int GetObject(IntPtr h, int size, ref BITMAP bm);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr h);
    [DllImport("gdi32.dll")] private static extern int GetDIBits(IntPtr hdc, IntPtr hbm, uint start, uint lines, [Out] byte[] bits, ref BITMAPINFO bmi, uint usage);
    [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr hwnd, IntPtr hdc);

    /// <summary>The size icons are read at: the largest one Windows keeps, scaled down when drawn.</summary>
    private const int IconPx = 256;

    /// <summary>Icon of a file/program/shortcut, with transparency, at the requested size.</summary>
    public static ImageSource LoadIcon(string path, int px = IconPx)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        IntPtr unk = IntPtr.Zero, hbm = IntPtr.Zero;
        IShellItemImageFactory factory = null;
        try
        {
            var iid = typeof(IShellItemImageFactory).GUID;
            if (SHCreateItemFromParsingName(path, IntPtr.Zero, ref iid, out unk) != 0 || unk == IntPtr.Zero) return null;
            factory = (IShellItemImageFactory)Marshal.GetObjectForIUnknown(unk);
            // SIIGBF_BIGGERSIZEOK | SIIGBF_ICONONLY
            if (factory.GetImage(new SIZE { cx = px, cy = px }, 0x1 | 0x4, out hbm) != 0 || hbm == IntPtr.Zero) return null;
            return FromHBitmap(hbm);
        }
        catch { return null; }
        finally
        {
            if (hbm != IntPtr.Zero) DeleteObject(hbm);
            // The wrapper holds its own reference: released now, not whenever the garbage collector gets to it.
            if (factory != null) Marshal.ReleaseComObject(factory);
            if (unk != IntPtr.Zero) Marshal.Release(unk);
        }
    }

    private static BitmapSource FromHBitmap(IntPtr hbm)
    {
        var bm = new BITMAP();
        if (GetObject(hbm, Marshal.SizeOf<BITMAP>(), ref bm) == 0) return null;
        int w = bm.bmWidth, h = Math.Abs(bm.bmHeight);
        if (w <= 0 || h <= 0) return null;
        var bmi = new BITMAPINFO { biSize = 40, biWidth = w, biHeight = -h, biPlanes = 1, biBitCount = 32 };
        var px = new byte[w * h * 4];
        IntPtr dc = GetDC(IntPtr.Zero);
        try { if (GetDIBits(dc, hbm, 0, (uint)h, px, ref bmi, 0) == 0) return null; }
        finally { ReleaseDC(IntPtr.Zero, dc); }

        bool hasAlpha = false;
        for (int i = 3; i < px.Length; i += 4) if (px[i] != 0) { hasAlpha = true; break; }
        if (!hasAlpha) for (int i = 3; i < px.Length; i += 4) px[i] = 255;

        var src = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, px, w * 4);
        src.Freeze();
        return src;
    }

    [ComImport, Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItem
    {
        [PreserveSig] int BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, out IntPtr ppv);
        [PreserveSig] int GetParent(out IntPtr ppsi);
        [PreserveSig] int GetDisplayName(uint sigdn, out IntPtr name);
    }

    /// <summary>Display name of a shell item (e.g., "Microsoft Teams" for shell:AppsFolder\…).</summary>
    public static string DisplayName(string parsingName)
    {
        IntPtr unk = IntPtr.Zero, name = IntPtr.Zero;
        IShellItem item = null;
        try
        {
            var iid = typeof(IShellItem).GUID;
            if (SHCreateItemFromParsingName(parsingName, IntPtr.Zero, ref iid, out unk) != 0 || unk == IntPtr.Zero) return null;
            item = (IShellItem)Marshal.GetObjectForIUnknown(unk);
            if (item.GetDisplayName(0 /* SIGDN_NORMALDISPLAY */, out name) != 0) return null;
            return Marshal.PtrToStringUni(name);
        }
        catch { return null; }
        finally
        {
            if (name != IntPtr.Zero) Marshal.FreeCoTaskMem(name);
            if (item != null) Marshal.ReleaseComObject(item);
            if (unk != IntPtr.Zero) Marshal.Release(unk);
        }
    }

    // ---- Icons of programs without a large version ----
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern IntPtr LoadLibraryEx(string file, IntPtr h, uint flags);
    [DllImport("kernel32.dll")] private static extern bool FreeLibrary(IntPtr h);
    private delegate bool EnumResNameProc(IntPtr module, IntPtr type, IntPtr name, IntPtr param);
    // Unicode, like FindResourceW below: the ANSI version hands the callback names that PtrToStringUni misreads, and the
    // icon group of some programs has a name (Chromium browsers, cmd.exe).
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "EnumResourceNamesW")] private static extern bool EnumResourceNames(IntPtr module, IntPtr type, EnumResNameProc proc, IntPtr param);
    [DllImport("kernel32.dll")] private static extern IntPtr FindResource(IntPtr module, IntPtr name, IntPtr type);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "FindResourceW")] private static extern IntPtr FindResource(IntPtr module, string name, IntPtr type);
    [DllImport("kernel32.dll")] private static extern IntPtr LoadResource(IntPtr module, IntPtr res);
    [DllImport("kernel32.dll")] private static extern IntPtr LockResource(IntPtr data);
    [DllImport("kernel32.dll")] private static extern uint SizeofResource(IntPtr module, IntPtr res);
    [DllImport("user32.dll")] private static extern IntPtr CreateIconFromResourceEx(IntPtr bits, uint size, bool icon, uint ver, int cx, int cy, uint flags);
    [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr h);

    /// <summary>
    /// Largest icon embedded in the executable, at its original size, only if it is smaller than 256 px.
    /// For such programs Windows returns the small icon inside a frame, which looks tiny in the dock;
    /// the original icon, scaled by the dock in high quality, looks much better.
    /// Returns null if the file has a large icon or no icons at all.
    /// </summary>
    public static ImageSource LoadSmallNativeIcon(string exe) => LoadNativeIcon(exe, out int size) is var icon && size < IconPx ? icon : null;

    /// <summary>Size in pixels of the largest icon embedded in the executable (0 if it has none).</summary>
    public static int NativeIconSize(string exe)
    {
        LoadNativeIcon(exe, out int size, measureOnly: true);
        return size;
    }

    /// <summary>
    /// Largest icon embedded in the executable, at its original size; <paramref name="size"/> receives that size
    /// (0 if there is none). Icons of 256 px are not decoded here (the shell gives them in full quality).
    /// </summary>
    private static ImageSource LoadNativeIcon(string exe, out int size, bool measureOnly = false)
    {
        size = 0;
        if (string.IsNullOrWhiteSpace(exe) || !File.Exists(exe)) return null;
        // Mapped only as a resource file: no code of the program is loaded or run.
        IntPtr mod = LoadLibraryEx(exe, IntPtr.Zero, 0x2 | 0x20); // LOAD_LIBRARY_AS_DATAFILE | LOAD_LIBRARY_AS_IMAGE_RESOURCE
        if (mod == IntPtr.Zero) return null;
        try
        {
            // First icon group (the one Explorer uses for index 0). A name that is a string is copied inside the
            // callback: its pointer is only valid there.
            IntPtr groupId = IntPtr.Zero;
            string groupName = null;
            EnumResourceNames(mod, (IntPtr)14, (m, t, n, p) =>
            {
                if (((long)n >> 16) == 0) groupId = n; else groupName = Marshal.PtrToStringUni(n);
                return false;
            }, IntPtr.Zero);
            if (groupId == IntPtr.Zero && groupName == null) return null;
            IntPtr groupRes = groupName != null ? FindResource(mod, groupName, (IntPtr)14) : FindResource(mod, groupId, (IntPtr)14);
            if (groupRes == IntPtr.Zero) return null;
            IntPtr dir = LockResource(LoadResource(mod, groupRes));
            if (dir == IntPtr.Zero) return null;

            int count = Marshal.ReadInt16(dir, 4), best = -1, bestSize = 0, bestBits = 0;
            for (int i = 0; i < count; i++)
            {
                IntPtr e = dir + 6 + i * 14;
                int entrySize = Marshal.ReadByte(e) == 0 ? 256 : Marshal.ReadByte(e);
                int bits = Marshal.ReadInt16(e, 6);
                if (entrySize > bestSize || (entrySize == bestSize && bits > bestBits)) { best = i; bestSize = entrySize; bestBits = bits; }
            }
            size = Math.Max(0, bestSize);
            if (best < 0 || bestSize >= IconPx || measureOnly) return null;

            int id = (ushort)Marshal.ReadInt16(dir + 6 + best * 14, 12);
            IntPtr res = FindResource(mod, (IntPtr)id, (IntPtr)3); // RT_ICON
            if (res == IntPtr.Zero) return null;
            IntPtr hIcon = CreateIconFromResourceEx(LockResource(LoadResource(mod, res)), SizeofResource(mod, res), true, 0x30000, bestSize, bestSize, 0);
            if (hIcon == IntPtr.Zero) return null;
            try
            {
                var src = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(hIcon, System.Windows.Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                src.Freeze();
                return src;
            }
            finally { DestroyIcon(hIcon); }
        }
        catch { return null; }
        finally { FreeLibrary(mod); }
    }

    // ---- Icons of packaged (Store / MSIX) apps ----
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetPackagesByPackageFamily(string family, ref uint count, IntPtr[] fullNames, ref uint bufferLength, char[] buffer);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetPackagePathByFullName(string fullName, ref uint length, StringBuilder path);

    /// <summary>Install folder of a package family (e.g. "Microsoft.WindowsCalculator_8wekyb3d8bbwe"), or null.</summary>
    internal static string PackageFolder(string family)
    {
        uint count = 0, length = 0;
        if (GetPackagesByPackageFamily(family, ref count, null, ref length, null) != 122 /* ERROR_INSUFFICIENT_BUFFER */ || count == 0)
            return null;
        var names = new IntPtr[count];
        var buffer = new char[length];
        if (GetPackagesByPackageFamily(family, ref count, names, ref length, buffer) != 0) return null;
        string fullName = new string(buffer, 0, Array.IndexOf(buffer, '\0') is int end && end >= 0 ? end : buffer.Length);
        uint pathLength = 0;
        GetPackagePathByFullName(fullName, ref pathLength, null);
        if (pathLength == 0) return null;
        var path = new StringBuilder((int)pathLength);
        return GetPackagePathByFullName(fullName, ref pathLength, path) == 0 ? path.ToString() : null;
    }

    /// <summary>
    /// The sharpest icon of a packaged app, from its own files. Windows hands the dock the variant made for the
    /// taskbar, which in some packages is only 24 px and looks blurred when enlarged. This reads the
    /// package manifest and compares: the logo variants without a background plate (best for a dark dock), the
    /// other logo variants, and the icon of the app's executable; the largest one wins.
    /// </summary>
    public static ImageSource LoadPackagedIcon(string aumid)
    {
        try
        {
            int bang = aumid.IndexOf('!');
            if (bang <= 0) return null;
            string family = aumid.Substring(0, bang), appId = aumid.Substring(bang + 1);
            string folder = PackageFolder(family);
            if (folder == null) return null;
            var manifest = System.Xml.Linq.XDocument.Load(System.IO.Path.Combine(folder, "AppxManifest.xml"));
            var app = manifest.Descendants().FirstOrDefault(e => e.Name.LocalName == "Application" && (string)e.Attribute("Id") == appId);
            var visual = app?.Descendants().FirstOrDefault(e => e.Name.LocalName == "VisualElements");
            string logo = (string)visual?.Attribute("Square44x44Logo");
            if (logo == null) return null;

            // Logo files: Name.png and Name.<qualifiers>.png (targetsize-256_altform-unplated, scale-200…).
            // High-contrast and light-theme variants are left out.
            string dir = System.IO.Path.Combine(folder, System.IO.Path.GetDirectoryName(logo) ?? "");
            string name = System.IO.Path.GetFileNameWithoutExtension(logo);
            string bestFile = null;
            int bestScore = 0, bestSize = 0;
            foreach (var file in Directory.EnumerateFiles(dir, name + "*.png"))
            {
                string q = System.IO.Path.GetFileNameWithoutExtension(file).Substring(name.Length).ToLowerInvariant();
                if (q.Length > 0 && q[0] != '.') continue;
                if (q.Contains("contrast-") || q.Contains("lightunplated") || q.Contains("theme-light")) continue;
                int px = PngWidth(file);
                int score = q.Contains("altform-unplated") ? px * 2 : px;
                if (score > bestScore) { bestScore = score; bestSize = px; bestFile = file; }
            }

            // The executable's icon, when it is larger than every logo (common in Electron apps).
            string exe = (string)app.Attribute("Executable");
            string exePath = exe == null ? null : System.IO.Path.Combine(folder, exe);
            int exeSize = exePath != null && File.Exists(exePath) ? NativeIconSize(exePath) : 0;
            if (exeSize > bestScore && exeSize > bestSize)
                return exeSize >= IconPx ? LoadIcon(exePath) : LoadSmallNativeIcon(exePath);
            if (bestFile == null) return null;
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.UriSource = new Uri(bestFile);
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch { return null; }
    }

    /// <summary>Width of a PNG image, read from its header (0 if it cannot be read).</summary>
    private static int PngWidth(string file)
    {
        try
        {
            var header = new byte[24];
            using (var fs = File.OpenRead(file)) if (fs.Read(header, 0, 24) < 24) return 0;
            return (header[16] << 24) | (header[17] << 16) | (header[18] << 8) | header[19];
        }
        catch { return 0; }
    }

    /// <summary>
    /// Installed executable of a ClickOnce application (.appref-ms), looked up in the
    /// %LOCALAPPDATA%\Apps\2.0 cache by manifest name; the most recent one if there are several.
    /// </summary>
    private static string ResolveClickOnce(string appref)
    {
        try
        {
            string text = File.ReadAllText(appref);
            int end = text.IndexOf(".application", StringComparison.OrdinalIgnoreCase);
            if (end < 0) return null;
            int start = text.LastIndexOfAny(new[] { '/', '\\', '#' }, end) + 1;
            string name = text.Substring(start, end - start) + ".exe";
            string cache = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Apps", "2.0");
            if (!Directory.Exists(cache)) return null;
            return new DirectoryInfo(cache).EnumerateFiles(name, SearchOption.AllDirectories)
                .OrderByDescending(f => f.LastWriteTimeUtc).FirstOrDefault()?.FullName;
        }
        catch { return null; }
    }

    // ---- Shortcuts ----
    [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
    private class ShellLinkCoClass { }

    [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellLinkW
    {
        // The whole table up to SetPath, in Windows' order: COM calls a method by its place in it.
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder file, int cch, IntPtr findData, uint flags);
        void GetIDList(out IntPtr pidl);
        void SetIDList(IntPtr pidl);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder name, int cch);
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string name);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder dir, int cch);
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string dir);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder args, int cch);
        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string args);
        void GetHotkey(out short hotkey);
        void SetHotkey(short hotkey);
        void GetShowCmd(out int showCmd);
        void SetShowCmd(int showCmd);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int cch, out int index);
        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string path, int index);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string path, uint reserved);
        void Resolve(IntPtr hwnd, uint flags);
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string file);
    }

    // ---- The icon an app gives its own shortcuts ----
    // An app that lets its user choose the colour of its icon writes the chosen one to its own folder and
    // points its shortcuts (Start menu, desktop, taskbar) at it. The dock, which points at the program, follows it:
    // for a program, the .ico that its shortcuts name, when that file lives in the program's own folder (an icon
    // chosen by hand for one shortcut, from anywhere else, is left alone). The file is read directly: the shell's
    // icon cache keeps the old picture of a path whose file changed.

    /// <summary>Folders whose shortcuts are read (the self-test points it at its own).</summary>
    internal static string[] ShortcutFoldersOverride;

    private static IEnumerable<string> ShortcutFolders() => ShortcutFoldersOverride ?? new[]
    {
        Environment.GetFolderPath(Environment.SpecialFolder.Programs),
        Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms),
        Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
        Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory),
        System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar"),
    };

    private static readonly Dictionary<string, (DateTime Written, LinkInfo Link)> linkCache = new(StringComparer.OrdinalIgnoreCase);
    private static Dictionary<string, string> themedIcons;
    private static DateTime themedIconsAt;
    /// <summary>The icon dates are compared off the window's thread (DockManager.RefreshIconsAsync): one reader at a time.</summary>
    private static readonly object themedLock = new();
    /// <summary>A shortcut of the folders was created, changed, renamed or deleted since they were last read.</summary>
    private static volatile bool themedDirty;
    private static List<FileSystemWatcher> themedWatchers;

    /// <summary>Forgets what was read, so the next question reads the folders again (the self-test).</summary>
    internal static void ForgetThemedIcons() { lock (themedLock) { themedIcons = null; linkCache.Clear(); } }

    /// <summary>The icon file the program's own shortcuts show, from the program's folder; null if there is none.</summary>
    public static string ThemedIconPath(string exe)
    {
        if (string.IsNullOrWhiteSpace(exe) || !exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return null;
        return ThemedIcons().TryGetValue(exe, out var ico) ? ico : null;
    }

    /// <summary>
    /// Windows tells when a shortcut of the folders changes, so they are not walked again until one does (the walk
    /// opens every shortcut: hundreds on a typical machine). Every 5 minutes they are walked anyway, for a change
    /// the watchers missed (a folder created later, a network folder). The self-test's own folders are not watched.
    /// </summary>
    private static void WatchShortcutFolders()
    {
        if (themedWatchers != null || ShortcutFoldersOverride != null) return;
        themedWatchers = new List<FileSystemWatcher>();
        foreach (var folder in ShortcutFolders().Where(f => !string.IsNullOrEmpty(f) && Directory.Exists(f)))
        {
            try
            {
                var w = new FileSystemWatcher(folder, "*.lnk")
                {
                    IncludeSubdirectories = true,
                    NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite | NotifyFilters.CreationTime,
                };
                FileSystemEventHandler dirty = (s, e) => themedDirty = true;
                w.Created += dirty; w.Changed += dirty; w.Deleted += dirty;
                w.Renamed += (s, e) => themedDirty = true;
                w.Error += (s, e) => themedDirty = true;   // too many changes at once: walk them all again
                w.EnableRaisingEvents = true;
                themedWatchers.Add(w);
            }
            catch (Exception ex) { Program.Log("Could not watch " + folder + ": " + ex.Message); }
        }
    }

    /// <summary>
    /// Program → icon, from every shortcut of the folders. Read again only when a shortcut changed (or every 5 minutes;
    /// every 5 s for folders that are not watched), and a shortcut only when its date changed. When several shortcuts
    /// of one program name different icons, the newest file wins.
    /// </summary>
    private static Dictionary<string, string> ThemedIcons()
    {
        lock (themedLock) return ThemedIconsLocked();
    }

    /// <summary>Every shortcut under a folder; a subfolder that cannot be opened is skipped, not the whole folder.</summary>
    private static readonly EnumerationOptions AllLinks = new()
    {
        RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = 0,
    };

    private static Dictionary<string, string> ThemedIconsLocked()
    {
        WatchShortcutFolders();
        var maxAge = themedWatchers is { Count: > 0 } ? TimeSpan.FromMinutes(5) : TimeSpan.FromSeconds(5);
        if (themedIcons != null && !themedDirty && DateTime.UtcNow - themedIconsAt < maxAge) return themedIcons;
        themedDirty = false;   // before the walk: a change during it is seen by the next one
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var folder in ShortcutFolders().Where(f => !string.IsNullOrEmpty(f) && Directory.Exists(f)))
        {
            List<string> links;
            try { links = Directory.EnumerateFiles(folder, "*.lnk", AllLinks).ToList(); } catch { continue; }
            foreach (var lnk in links)
            {
                seen.Add(lnk);
                DateTime written;
                try { written = File.GetLastWriteTimeUtc(lnk); } catch { continue; }
                if (!linkCache.TryGetValue(lnk, out var e) || e.Written != written) linkCache[lnk] = e = (written, ReadLink(lnk));
                var (target, icon, _) = e.Link;
                if (target == null || icon == null || !icon.EndsWith(".ico", StringComparison.OrdinalIgnoreCase)) continue;
                string dir = System.IO.Path.GetDirectoryName(target);
                if (string.IsNullOrEmpty(dir) || !icon.StartsWith(dir + "\\", StringComparison.OrdinalIgnoreCase) || !File.Exists(icon)) continue;
                if (map.TryGetValue(target, out var other) && File.GetLastWriteTimeUtc(other) >= File.GetLastWriteTimeUtc(icon)) continue;
                map[target] = icon;
            }
        }
        foreach (var gone in linkCache.Keys.Where(k => !seen.Contains(k)).ToList()) linkCache.Remove(gone);
        themedIcons = map;
        themedIconsAt = DateTime.UtcNow;
        return map;
    }

    /// <summary>
    /// What a shortcut names, null where it names nothing: its program, its icon file, and the key its windows are
    /// matched by (the program or, for a shell object without a file, "aumid:…").
    /// </summary>
    internal sealed record LinkInfo(string Target, string Icon, string Key);

    public static bool IsLink(string path) => path != null && path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase);

    /// <summary>Reads a shortcut; every field is null if it cannot be read.</summary>
    internal static LinkInfo ReadLink(string lnk)
    {
        object link = null;
        try
        {
            link = new ShellLinkCoClass();
            ((IPersistFile)link).Load(lnk, 0);
            var sb = new StringBuilder(1024);
            ((IShellLinkW)link).GetPath(sb, sb.Capacity, IntPtr.Zero, 0);
            string target = Environment.ExpandEnvironmentVariables(sb.ToString());
            if (string.IsNullOrWhiteSpace(target)) target = null;
            return new LinkInfo(target, LinkIcon((IShellLinkW)link), target ?? LinkKey(link));
        }
        catch { return new LinkInfo(null, null, null); }
        finally { if (link != null) Marshal.ReleaseComObject(link); }
    }

    private static string LinkIcon(IShellLinkW link)
    {
        try
        {
            var sb = new StringBuilder(1024);
            link.GetIconLocation(sb, sb.Capacity, out _);
            string icon = Environment.ExpandEnvironmentVariables(sb.ToString());
            return string.IsNullOrWhiteSpace(icon) ? null : icon;
        }
        catch { return null; }
    }

    /// <summary>
    /// Links to shell objects (e.g., Control Panel) have no file target: they are matched by the AppUserModelID stored
    /// in the link, which their windows also carry. A link to a shell place with none of its own ("This PC", "Home")
    /// opens an Explorer window.
    /// </summary>
    private static string LinkKey(object link)
    {
        string aumid = WindowTracker.LinkAumid(link) ?? (LinkToShellPlace((IShellLinkW)link) ? WindowTracker.ExplorerAumid : null);
        return aumid == null ? null : WindowTracker.AumidPrefix + aumid;
    }

    /// <summary>
    /// The icon chosen by hand for one shortcut: the one it names when that is not its program nor a file of the
    /// program's folder (those are the program's own icons, which <see cref="ThemedIconPath"/> follows). null if none.
    /// <paramref name="link"/> is the shortcut if it was already read.
    /// </summary>
    public static string ChosenIconPath(string lnk, LinkInfo link = null)
    {
        if (!IsLink(lnk) || !File.Exists(lnk)) return null;
        var (target, icon, _) = link ?? ReadLink(lnk);
        if (icon == null || !File.Exists(icon)) return null;
        if (target != null)
        {
            if (string.Equals(icon, target, StringComparison.OrdinalIgnoreCase)) return null;
            string dir = System.IO.Path.GetDirectoryName(target);
            if (!string.IsNullOrEmpty(dir) && icon.StartsWith(dir + "\\", StringComparison.OrdinalIgnoreCase)) return null;
        }
        return icon;
    }

    /// <summary>A shortcut to a program with an icon (the self-test makes its own with this).</summary>
    internal static void WriteLink(string lnk, string target, string icon)
    {
        object link = new ShellLinkCoClass();
        try
        {
            ((IShellLinkW)link).SetPath(target);
            if (icon != null) ((IShellLinkW)link).SetIconLocation(icon, 0);
            ((IPersistFile)link).Save(lnk, true);
        }
        finally { Marshal.ReleaseComObject(link); }
    }

    /// <summary>
    /// An icon chosen by hand (in the settings, or in a shortcut's properties): an .ico is read straight from the file,
    /// since the shell's icon cache keeps the old picture of a file that changed; anything else through the shell.
    /// </summary>
    public static ImageSource LoadChosenIcon(string path) =>
        path.EndsWith(".ico", StringComparison.OrdinalIgnoreCase) ? LoadIconFile(path) : LoadIcon(path);

    /// <summary>An .ico read straight from the file, at the size nearest to <paramref name="px"/>.</summary>
    public static ImageSource LoadIconFile(string ico, int px = IconPx)
    {
        try
        {
            using var s = File.OpenRead(ico);
            var dec = new IconBitmapDecoder(s, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            var frame = dec.Frames.OrderBy(f => Math.Abs(f.PixelWidth - px)).ThenByDescending(f => f.PixelWidth).First();
            frame.Freeze();
            return frame;
        }
        catch { return null; }
    }

    /// <summary>
    /// What the icon of a dock item depends on, as cheap file dates: the icon chosen in the settings, the shortcut
    /// itself (its icon can be changed in its properties), the program, the icon its shortcuts name (an app may
    /// let its user choose its colour) and, for packaged apps (Store, Teams, Terminal…), the installed package, whose folder carries its
    /// version. When any of them changes the dock reads the icon again, without restarting.
    /// </summary>
    public static string IconSignature(string path, string chosenIcon, string exe)
    {
        static long Date(string f)
        {
            try { return !string.IsNullOrWhiteSpace(f) && File.Exists(f) ? File.GetLastWriteTimeUtc(f).Ticks : 0; }
            catch { return 0; }
        }
        try
        {
            string sig = chosenIcon + ":" + Date(chosenIcon) + "|" + Date(path);
            if (string.IsNullOrWhiteSpace(exe)) return sig;
            if (exe.StartsWith(WindowTracker.AumidPrefix, StringComparison.Ordinal))
            {
                string aumid = exe.Substring(WindowTracker.AumidPrefix.Length);
                int bang = aumid.IndexOf('!');
                return sig + "|" + (bang > 0 ? PackageFolder(aumid.Substring(0, bang)) : null);
            }
            string themed = ThemedIconPath(exe);
            return sig + "|" + Date(exe) + "|" + themed + ":" + Date(themed);
        }
        catch { return ""; }
    }

    /// <summary>Opens a file, folder or web address with the program Windows associates with it; errors are ignored.</summary>
    public static void Open(string target)
    {
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(target) { UseShellExecute = true })?.Dispose(); }
        catch { }
    }

    /// <summary>Opens an Explorer window with the file or folder selected; errors are ignored.</summary>
    public static void ShowInExplorer(string path)
    {
        try { System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + path + "\"")?.Dispose(); }
        catch { }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHGetNameFromIDList(IntPtr pidl, uint sigdn, out IntPtr name);

    /// <summary>Whether a link points to a place of the shell namespace ("::{CLSID}") instead of a file.</summary>
    private static bool LinkToShellPlace(IShellLinkW link)
    {
        IntPtr pidl = IntPtr.Zero, name = IntPtr.Zero;
        try
        {
            link.GetIDList(out pidl);
            if (pidl == IntPtr.Zero || SHGetNameFromIDList(pidl, 0x80028000 /* SIGDN_DESKTOPABSOLUTEPARSING */, out name) != 0) return false;
            return Marshal.PtrToStringUni(name)?.StartsWith("::{", StringComparison.Ordinal) == true;
        }
        catch { return false; }
        finally { Marshal.FreeCoTaskMem(name); Marshal.FreeCoTaskMem(pidl); }
    }

    /// <summary>
    /// Actual program a .lnk points to (or the file itself if it is not a shortcut); <paramref name="link"/> is the
    /// shortcut if it was already read.
    /// </summary>
    public static string ResolveTarget(string path, LinkInfo link = null)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        // Store apps: identified by their AppUserModelID (shell:AppsFolder\<AUMID>).
        const string appsFolder = "shell:AppsFolder\\";
        if (path.StartsWith(appsFolder, StringComparison.OrdinalIgnoreCase)) return WindowTracker.AumidPrefix + path.Substring(appsFolder.Length);
        if (path.EndsWith(".appref-ms", StringComparison.OrdinalIgnoreCase)) return ResolveClickOnce(path) ?? path;
        return IsLink(path) ? (link ?? ReadLink(path)).Key : path;
    }
}

/// <summary>A monitor with its area in physical pixels and its DPI scale.</summary>
internal sealed class MonitorInfo
{
    public IntPtr Handle;
    public Native.RECT Bounds;
    public string Device;
    /// <summary>
    /// Device path of the physical screen (it names the model and the connector, so it survives a restart or a change
    /// of the order of the screens); "" if Windows gives none.
    /// </summary>
    public string Id = "";
    public bool Primary;
    public uint Dpi = 96;
    public double Scale => Dpi / 96.0;
}

internal static class Monitors
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DISPLAY_DEVICE
    {
        public int cb;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
        public int StateFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool EnumDisplayDevices(string device, uint index, ref DISPLAY_DEVICE info, uint flags);

    /// <summary>The device path of the first active screen attached to a display ("" if there is none).</summary>
    private static string ScreenId(string device)
    {
        try
        {
            for (uint i = 0; i < 8; i++)
            {
                var dd = new DISPLAY_DEVICE { cb = Marshal.SizeOf<DISPLAY_DEVICE>() };
                // EDD_GET_DEVICE_INTERFACE_NAME: \\?\DISPLAY#<model>#<connector>#{…} instead of a generic name.
                if (!EnumDisplayDevices(device, i, ref dd, 1)) break;
                if ((dd.StateFlags & 1) != 0 && !string.IsNullOrEmpty(dd.DeviceID)) return dd.DeviceID; // DISPLAY_DEVICE_ACTIVE
            }
        }
        catch { }
        return "";
    }

    private static List<MonitorInfo> cached;
    private static DateTime cachedAt;

    /// <summary>
    /// Forgets the screens read before (a screen was connected or disconnected, or its resolution or scale changed:
    /// WM_DISPLAYCHANGE, WM_DPICHANGED), so the next question reads them again.
    /// </summary>
    public static void Forget() => cached = null;

    /// <summary>
    /// All monitors, ordered left to right. Asked every second by each dock and on every change of the window in front,
    /// so the answer is kept until Windows says the screens changed (<see cref="Forget"/>), or for 30 s at most.
    /// </summary>
    public static List<MonitorInfo> All()
    {
        if (cached != null && DateTime.UtcNow - cachedAt < TimeSpan.FromSeconds(30)) return new List<MonitorInfo>(cached);
        var list = ReadAll();
        cached = list;
        cachedAt = DateTime.UtcNow;
        return new List<MonitorInfo>(list);
    }

    private static List<MonitorInfo> ReadAll()
    {
        var list = new List<MonitorInfo>();
        Native.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr h, IntPtr hdc, ref Native.RECT r, IntPtr d) =>
        {
            var mi = new Native.MONITORINFOEX { cbSize = Marshal.SizeOf<Native.MONITORINFOEX>() };
            if (Native.GetMonitorInfo(h, ref mi))
            {
                uint dpi = 96;
                try { if (Native.GetDpiForMonitor(h, 0, out uint dx, out _) == 0 && dx > 0) dpi = dx; } catch { }
                list.Add(new MonitorInfo
                {
                    Handle = h, Bounds = mi.rcMonitor, Device = mi.szDevice, Id = ScreenId(mi.szDevice),
                    Primary = (mi.dwFlags & 1) != 0, Dpi = dpi,
                });
            }
            return true;
        }, IntPtr.Zero);
        list.Sort((a, b) => a.Bounds.Left != b.Bounds.Left ? a.Bounds.Left.CompareTo(b.Bounds.Left) : a.Bounds.Top.CompareTo(b.Bounds.Top));
        return list;
    }

    /// <summary>Example screens shown in the settings window of a test screenshot (--sample); null = the real ones.</summary>
    public static List<MonitorInfo> Sample;

    /// <summary>The screens the settings window lists: the real ones, or the example ones of a test screenshot.</summary>
    public static List<MonitorInfo> Listed() => Sample ?? All();

    /// <summary>The connected monitor with that display name, or null.</summary>
    public static MonitorInfo Find(string device) => All().Find(m => string.Equals(m.Device, device, StringComparison.OrdinalIgnoreCase));

    /// <summary>The monitor the settings choose: the specific one if it is connected, otherwise the Windows primary display.</summary>
    public static MonitorInfo Chosen(DockConfig config)
    {
        var all = All();
        return Match(all, config) ?? all.Find(x => x.Primary) ?? all.FirstOrDefault();
    }

    /// <summary>
    /// The specific monitor of the settings among those of a list: the one with its id, or else one with the same display
    /// name and, if the id is known, the same resolution (Windows may have given the name to another screen). null if
    /// there is none, or if the settings choose no specific monitor.
    /// </summary>
    internal static MonitorInfo Match(List<MonitorInfo> list, DockConfig config)
    {
        if (string.IsNullOrEmpty(config.Monitor)) return null;
        bool known = !string.IsNullOrEmpty(config.MonitorId);
        return (known ? list.Find(m => string.Equals(m.Id, config.MonitorId, StringComparison.OrdinalIgnoreCase)) : null)
            ?? list.Find(m => string.Equals(m.Device, config.Monitor, StringComparison.OrdinalIgnoreCase)
                              && (!known || (m.Bounds.Width == config.MonitorWidth && m.Bounds.Height == config.MonitorHeight)));
    }

    /// <summary>Rectangles of the Windows taskbars (primary and secondary).</summary>
    public static List<Native.RECT> Taskbars()
    {
        var list = new List<Native.RECT>();
        Native.EnumWindows((h, l) =>
        {
            if (Native.IsTaskbarClass(Native.ClassOf(h)) && Native.IsWindowVisible(h) && Native.GetWindowRect(h, out var r))
                list.Add(r);
            return true;
        }, IntPtr.Zero);
        return list;
    }
}

/// <summary>Which programs have open windows (for the running indicator).</summary>
internal static class WindowTracker
{
    /// <summary>Prefix of the keys that identify an app by its AppUserModelID instead of by its path.</summary>
    public const string AumidPrefix = "aumid:";
    /// <summary>
    /// AppUserModelID of the File Explorer shortcut. Its windows do not carry it (Explorer sets it for the whole
    /// process), so it is given to them: without it they would not match the pinned icon.
    /// </summary>
    public const string ExplorerAumid = "Microsoft.Windows.Explorer";

    /// <summary>The AUMID an Explorer folder window stands for, given its executable and class; null for any other.</summary>
    public static string ExplorerWindowAumid(string path, string cls) =>
        cls == "CabinetWClass" && path != null && path.EndsWith(@"\explorer.exe", StringComparison.OrdinalIgnoreCase) ? ExplorerAumid : null;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetApplicationUserModelId(IntPtr process, ref uint length, StringBuilder id);

    [StructLayout(LayoutKind.Sequential)]
    private struct PROPERTYKEY { public Guid fmtid; public uint pid; }

    [StructLayout(LayoutKind.Sequential)]
    private struct PROPVARIANT { public ushort vt, r1, r2, r3; public IntPtr p, p2; }

    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyStore
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int GetAt(uint index, out PROPERTYKEY key);
        [PreserveSig] int GetValue(ref PROPERTYKEY key, out PROPVARIANT value);
    }

    [DllImport("shell32.dll")]
    private static extern int SHGetPropertyStoreForWindow(IntPtr hwnd, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out IPropertyStore store);

    [DllImport("ole32.dll")]
    private static extern int PropVariantClear(ref PROPVARIANT pv);

    /// <summary>The System.AppUserModel.ID property of a property store (a window's or a shell link's), or null.</summary>
    private static string StoredAumid(IPropertyStore store)
    {
        var key = new PROPERTYKEY { fmtid = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), pid = 5 };
        if (store.GetValue(ref key, out var pv) != 0) return null;
        try { return pv.vt == 31 /* VT_LPWSTR */ ? Marshal.PtrToStringUni(pv.p) : null; }
        finally { PropVariantClear(ref pv); }
    }

    /// <summary>AppUserModelID explicitly assigned to the window (used by UWP apps and some desktop apps).</summary>
    private static string WindowAumid(IntPtr hwnd)
    {
        IPropertyStore store = null;
        try
        {
            var iid = typeof(IPropertyStore).GUID;
            if (SHGetPropertyStoreForWindow(hwnd, ref iid, out store) != 0 || store == null) return null;
            return StoredAumid(store);
        }
        catch { return null; }
        finally { if (store != null) Marshal.ReleaseComObject(store); }
    }

    /// <summary>AppUserModelID stored in a shell link (System.AppUserModel.ID), or null.</summary>
    public static string LinkAumid(object link)
    {
        try { return link is IPropertyStore store ? StoredAumid(store) : null; }
        catch { return null; }
    }

    /// <summary>AppUserModelID of the process if it belongs to a package (Store / MSIX apps).</summary>
    private static string ProcessAumid(uint pid)
    {
        IntPtr h = Native.OpenProcess(Native.PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
        if (h == IntPtr.Zero) return null;
        try
        {
            uint len = 256;
            var sb = new StringBuilder((int)len);
            return GetApplicationUserModelId(h, ref len, sb) == 0 ? sb.ToString() : null;
        }
        finally { Native.CloseHandle(h); }
    }

    /// <summary>Comparable form of an item key: an "aumid:…" key as is, a file path made absolute.</summary>
    public static string Normalize(string key)
    {
        if (key.StartsWith(AumidPrefix, StringComparison.Ordinal)) return key;
        try { return System.IO.Path.GetFullPath(key); } catch { return key; }
    }

    /// <summary>An open window: how to launch its app (path or "aumid:…"), its executable, and its AUMID if it has one.</summary>
    public sealed record OpenApp(string Launch, string Path, string Aumid);

    /// <summary>Windows found by the last <see cref="Snapshot"/>, in Z order.</summary>
    public static List<OpenApp> LastApps { get; private set; } = new();

    /// <summary>
    /// Processes to terminate for "End task": the owners of the app's windows and, if it is a
    /// Store app, all processes of its package. Never includes Explorer or the UWP app host
    /// (ApplicationFrameHost), which are shared.
    /// </summary>
    public static List<uint> ProcessesFor(string key, IEnumerable<IntPtr> windows)
    {
        var pids = new HashSet<uint>();
        foreach (var h in windows)
        {
            Native.GetWindowThreadProcessId(h, out uint pid);
            if (pid != 0) pids.Add(pid);
        }
        if (key.StartsWith(AumidPrefix, StringComparison.Ordinal))
        {
            string aumid = key.Substring(AumidPrefix.Length);
            // Only the processes named as an executable of the package are asked for their AUMID (asking means
            // opening each process: hundreds of them); all of them if the package's folder cannot be read.
            var names = PackageExeNames(aumid);
            foreach (var p in System.Diagnostics.Process.GetProcesses())
            {
                using (p)
                {
                    if (names != null && !names.Contains(p.ProcessName)) continue;
                    if (string.Equals(ProcessAumid((uint)p.Id), aumid, StringComparison.OrdinalIgnoreCase)) pids.Add((uint)p.Id);
                }
            }
        }
        return pids.Where(Killable).ToList();
    }

    /// <summary>
    /// True if "End task" would terminate something. The owners of the app's windows are asked first, which is
    /// enough nearly always; the processes of a package are looked through only when they are not.
    /// </summary>
    public static bool AnyProcessFor(string key, IEnumerable<IntPtr> windows)
    {
        foreach (var h in windows)
        {
            Native.GetWindowThreadProcessId(h, out uint pid);
            if (pid != 0 && Killable(pid)) return true;
        }
        return key.StartsWith(AumidPrefix, StringComparison.Ordinal) && ProcessesFor(key, Array.Empty<IntPtr>()).Count > 0;
    }

    /// <summary>Not Muelle itself, nor Explorer or the UWP app host (ApplicationFrameHost), which are shared.</summary>
    private static bool Killable(uint pid)
    {
        if (pid == (uint)Environment.ProcessId) return false;
        string name = System.IO.Path.GetFileName(Native.ProcessImagePath(pid) ?? "");
        return !name.Equals("explorer.exe", StringComparison.OrdinalIgnoreCase)
            && !name.Equals("ApplicationFrameHost.exe", StringComparison.OrdinalIgnoreCase);
    }

    private static readonly Dictionary<string, HashSet<string>> packageExes = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The names (without ".exe") of the executables in the install folder of an app's package, or null if it cannot
    /// be read. Kept per folder: an update of the package installs it in a new folder, which is read again.
    /// </summary>
    private static HashSet<string> PackageExeNames(string aumid)
    {
        int bang = aumid.IndexOf('!');
        if (bang <= 0) return null;
        string folder;
        try { folder = Shell.PackageFolder(aumid.Substring(0, bang)); } catch { return null; }
        if (string.IsNullOrEmpty(folder)) return null;
        lock (packageExes)
        {
            if (packageExes.TryGetValue(folder, out var known)) return known;
            HashSet<string> names = null;
            try
            {
                names = Directory.EnumerateFiles(folder, "*.exe", SearchOption.AllDirectories)
                    .Select(System.IO.Path.GetFileNameWithoutExtension).ToHashSet(StringComparer.OrdinalIgnoreCase);
                if (names.Count == 0) names = null;
            }
            catch { names = null; }
            packageExes[folder] = names;
            return names;
        }
    }

    /// <summary>How a window is recognized: its executable, the AUMID of the window and that of its process (null where it has none).</summary>
    private readonly record struct Identity(string Path, string WindowAumid, string ProcessAumid);

    /// <summary>
    /// The identity of a window. <paramref name="seen"/> keeps what depends only on the process, for a walk of many windows.
    /// </summary>
    private static Identity Identify(IntPtr hwnd, string cls, uint pid, Dictionary<uint, (string Path, string Aumid)> seen = null)
    {
        if (seen == null || !seen.TryGetValue(pid, out var process))
        {
            process = (Native.ProcessImagePath(pid), ProcessAumid(pid));
            if (seen != null) seen[pid] = process;
        }
        return new Identity(process.Path, WindowAumid(hwnd) ?? ExplorerWindowAumid(process.Path, cls), process.Aumid);
    }

    /// <summary>Keys a window can match an icon by: its executable and its AUMID(s).</summary>
    public static List<string> KeysFor(IntPtr hwnd)
    {
        Native.GetWindowThreadProcessId(hwnd, out uint pid);
        var id = Identify(hwnd, Native.ClassOf(hwnd), pid);
        var keys = new List<string>();
        if (id.Path != null) keys.Add(id.Path);
        if (id.WindowAumid != null) keys.Add(AumidPrefix + id.WindowAumid);
        if (id.ProcessAumid != null) keys.Add(AumidPrefix + id.ProcessAumid);
        return keys;
    }

    public static Dictionary<string, List<IntPtr>> Snapshot()
    {
        var map = new Dictionary<string, List<IntPtr>>(StringComparer.OrdinalIgnoreCase);
        var seen = new Dictionary<uint, (string Path, string Aumid)>();
        var apps = new List<OpenApp>();
        uint self = (uint)Environment.ProcessId;
        Native.EnumWindows((h, l) =>
        {
            if (!Native.IsWindowVisible(h)) return true;
            if (Native.GetWindow(h, 4 /* GW_OWNER */) != IntPtr.Zero) return true;
            long ex = Native.GetWindowLongPtr(h, Native.GWL_EXSTYLE).ToInt64();
            if ((ex & Native.WS_EX_TOOLWINDOW) != 0) return true;
            if (Native.GetWindowTextLength(h) == 0) return true;
            if (Native.DwmGetWindowAttribute(h, 14 /* DWMWA_CLOAKED */, out int cloaked, 4) == 0 && cloaked != 0) return true;
            var cls = Native.ClassOf(h);
            if (Native.IsShellWindowClass(cls)) return true;
            Native.GetWindowThreadProcessId(h, out uint pid);
            if (pid == self) return true;
            var (path, winAumid, procAumid) = Identify(h, cls, pid, seen);
            if (path == null) return true;
            if (!map.TryGetValue(path, out var wins)) map[path] = wins = new List<IntPtr>();
            wins.Add(h);
            // Store apps are identified by their AppUserModelID (e.g., Teams).
            string aumid = winAumid ?? procAumid;
            if (aumid != null)
            {
                string key = AumidPrefix + aumid;
                if (!map.TryGetValue(key, out var awins)) map[key] = awins = new List<IntPtr>();
                awins.Add(h);
            }
            // Identity the app would be launched with: Store package, UWP frame, or executable.
            bool frameHost = path.EndsWith(@"\ApplicationFrameHost.exe", StringComparison.OrdinalIgnoreCase);
            string launch = procAumid != null ? AumidPrefix + procAumid
                          : frameHost ? (winAumid != null ? AumidPrefix + winAumid : null)
                          : path;
            if (launch != null) apps.Add(new OpenApp(launch, path, aumid == null ? null : AumidPrefix + aumid));
            return true;
        }, IntPtr.Zero);
        LastApps = apps;
        return map;
    }
}
