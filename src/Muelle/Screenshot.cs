//
//  Screenshot.cs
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

using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Muelle;

/// <summary>Test screenshots: writes what a window draws to a PNG file; the setup compiles this same file.</summary>
internal static class Screenshot
{
    /// <summary>The content of a window with its margins, on the window's own background.</summary>
    public static void SaveWindow(Window window, string path, Func<BitmapSource, BitmapSource> finish = null)
    {
        var content = (FrameworkElement)window.Content;
        // The content is drawn at its margin offset, so the image includes the margins.
        var size = new Size(content.ActualWidth + content.Margin.Left + content.Margin.Right,
                            content.ActualHeight + content.Margin.Top + content.Margin.Bottom);
        Save(content, size, VisualTreeHelper.GetDpi(content), window.Background, path, finish);
    }

    /// <summary>
    /// A visual on a background, at the given size in logical pixels; <paramref name="finish"/> may change the image
    /// before it is written.
    /// </summary>
    public static void Save(Visual content, Size size, DpiScale dpi, Brush background, string path, Func<BitmapSource, BitmapSource> finish = null)
    {
        int w = Math.Max(1, (int)Math.Ceiling(size.Width * dpi.DpiScaleX));
        int h = Math.Max(1, (int)Math.Ceiling(size.Height * dpi.DpiScaleY));
        var rtb = new RenderTargetBitmap(w, h, dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
        // Windows draw their background on the window itself, not on the content: paint it first.
        var back = new DrawingVisual();
        using (var dc = back.RenderOpen()) dc.DrawRectangle(background ?? Brushes.Transparent, null, new Rect(size));
        rtb.Render(back);
        rtb.Render(content);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(finish == null ? rtb : finish(rtb)));
        var dir = System.IO.Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        using var fs = File.Create(path);
        enc.Save(fs);
    }
}
