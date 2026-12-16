//
//  Product.cs
//  Muelle: a dock for Windows.
//
//  Copyright (C) 2026 Gabriel Castiglia. Licensed under the GNU GPL, version 2 only.
//  Date: December 16, 2026
//  SPDX-License-Identifier: GPL-2.0-only
//
//  This program is free software: you can redistribute it and/or modify it under the terms of
//  the GNU General Public License, version 2, as published by the Free Software Foundation.
//  It is distributed WITHOUT ANY WARRANTY. See the LICENSE file for details.
//

using Microsoft.Win32;

namespace Muelle;

/// <summary>What the program and its setup window both show or read; the setup compiles this same file.</summary>
internal static class Product
{
    public const string Repository = "https://github.com/Gabriel-Castiglia/muelle";
    public const string LicenseUrl = "https://www.gnu.org/licenses/old-licenses/gpl-2.0.html";
    /// <summary>The fonts of the interface, in order of preference (the last two for Japanese).</summary>
    public const string Fonts = "Segoe UI Variable Text, Segoe UI, Yu Gothic UI, Meiryo UI";

    /// <summary>The line under the name of the program: what it is and its version.</summary>
    public static string Subtitle(string version) =>
        Loc.tr("Dock para Windows  ·  versión ", "A dock for Windows  ·  version ", "Windows 用ドック  ·  バージョン ") + version;

    /// <summary>A value the installer stored in HKLM\Software\Muelle ("InstallFolder", "Language"); null if there is none.</summary>
    public static string InstalledValue(string name)
    {
        try
        {
            using var hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
            using var key = hklm.OpenSubKey(@"Software\Muelle");
            return key?.GetValue(name) as string;
        }
        catch { return null; }
    }
}
