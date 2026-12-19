using System;
using System.IO;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using OpenClipboard.Core;
using OpenClipboard.Platform;
using OpenClipboard.UI;

namespace OpenClipboard.Tests;

internal static partial class Program
{
    // Render the application itself on the private test desktop. Only the
    // four captions beside the window are part of the documentation.
    private static void CheckReadmeTour(string path, SerialWorker worker)
    {
        bool zh = Words.IsChinese;
        string L(string cn, string en) => zh ? cn : en;
        string output = ".build/previews/tour" + (zh ? "" : "-en");
        Directory.CreateDirectory(".build/previews");
        using var store = new History(path);
        var samples = Examples.Create(DateTime.Now);
        var lake = samples.Single(e => e.Item.Kind == Kind.Image);
        var named = lake.Item.With(title: L("湖畔日落", "Lakeside sunset"));
        samples[samples.IndexOf(lake)] = new Entry(named, lake.Attachment);
        store.AddSamples(samples);
        var panel = new MainWindow(store, worker)
        {
            Left = -21000, Top = -20000, WindowStartupLocation = WindowStartupLocation.Manual,
            ShowActivated = false, ShowInTaskbar = false, Width = 436, Height = 536
        };
        try
        {
            panel.AttachClipboard(listen: false);
            panel.Show();
            WaitFor(() => panel.List.Items.Count == 8 && panel.List.IsHitTestVisible, "tour sample history");
            Frame(1, L("呼出历史", "Open history"),
                L("把光标放在要粘贴的位置，\n按快捷键查看最近复制的内容。", "Focus the destination, then\nbring up your recent clips."),
                HotKeys.Default.Split([" + "], StringSplitOptions.None));

            panel.Search.Text = L("湖畔", "Lakeside");
            panel.Search.CaretIndex = panel.Search.Text.Length;
            WaitFor(() => panel.List.Items.Count == 2 && panel.List.IsHitTestVisible, "tour title and content search");
            Frame(2, L("查找图片", "Find an image"),
                L("输入「湖畔」，同时查找\n文字内容和图片标题。", "Type “Lakeside” to search\nboth text and image titles."), panel.Search.Text);

            KeyDown(panel, Key.Down);
            Check(panel.List.SelectedItem is Row row && row.Clip.Digest == named.Digest, "tour image selection");
            Frame(3, L("选中图片", "Pick the image"),
                L("按向下键选中「湖畔日落」。\n按回车就能取用。", "Move down to Lakeside sunset.\nPress Enter to use it right away."), "↓");

            KeyDown(panel, Key.Space);
            WaitFor(() => panel.Page.Content is DetailPage { Picture.Source: not null }, "tour preview");
            Frame(4, L("先看一眼", "Take a look"),
                L("空格放大预览。确认后按回车，\n有粘贴目标时会直接粘贴。", "Preview with Space. Press Enter\nto paste if a target is shown."), "Space", "Enter");
            uint sequence = SystemClipboard.Sequence;
            KeyDown(panel, Key.Enter);
            WaitFor(() => SystemClipboard.Sequence != sequence || panel.Toast.IsVisible, "tour confirmed the preview");
            Check(SystemClipboard.Sequence != sequence, "tour confirm " + panel.ToastText.Text);
            worker.Run(() => true).Wait();
            Pump();
            var image = Clipboard.GetImage();
            Check(image is { PixelWidth: 1280, PixelHeight: 800 }, "tour copied the full-size image");
        }
        finally
        {
            panel.Disconnect();
            panel.Close();
        }

        void Frame(int step, string title, string body, params string[] keys)
        {
            Pump();
            panel.UpdateLayout();
            var ui = panel.Surface;
            var shot = new RenderTargetBitmap((int)ui.ActualWidth, (int)ui.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            shot.Render(ui);
            var page = new DrawingVisual();
            static SolidColorBrush Ink(uint rgb) => new(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
            using (var pen = page.RenderOpen())
            {
                FormattedText Label(string text, double size, uint color, bool strong = false) =>
                    new(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
                        new Typeface(new FontFamily("Segoe UI, Microsoft YaHei UI"), FontStyles.Normal,
                            strong ? FontWeights.SemiBold : FontWeights.Normal, FontStretches.Normal),
                        size, Ink(color), 1);
                pen.DrawRectangle(new LinearGradientBrush(Ink(0xf8f9ff).Color, Ink(0xd8d8ff).Color, 30), null, new Rect(0, 0, 848, 600));
                for (int i = 0; i < 4; ++i)
                    pen.DrawRoundedRectangle(Ink(i == step - 1 ? 0x6255e6u : 0xd4d4eeu), null, new Rect(44 + i * 31, 168, 24, 5), 2, 2);
                pen.DrawText(Label(title, 34, 0x202340, true), new Point(42, 199));
                var description = Label(body, 18, 0x4e5270);
                description.LineHeight = 29;
                pen.DrawText(description, new Point(44, 263));
                double x = 44;
                foreach (string key in keys)
                {
                    var label = Label(key, 18, 0x4d42c9, true);
                    double w = Math.Max(48, Math.Ceiling(label.Width + 34));
                    pen.DrawRoundedRectangle(Ink(0xc6c5eb), null, new Rect(x, 365, w, 44), 9, 9);
                    pen.DrawRoundedRectangle(Brushes.White, new Pen(Ink(0xd6d7f0), 1), new Rect(x, 362, w, 44), 9, 9);
                    pen.DrawText(label, new Point(x + (w - label.Width) / 2, 384 - label.Height / 2));
                    x += w + 9;
                }
                var bounds = new Rect(376, 32, shot.PixelWidth, shot.PixelHeight);
                Check(bounds.Right <= 828 && bounds.Bottom <= 580 && description.Width < 320, "tour fits the page");
                for (int i = 14; i > 0; --i)
                    pen.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(3, 38, 32, 116)), null,
                        new Rect(bounds.X - i, bounds.Y + 7 - i, bounds.Width + 2*i, bounds.Height + 2*i), 16+i, 16+i);
                pen.DrawImage(shot, bounds);
            }
            var frame = new RenderTargetBitmap(848, 600, 96, 96, PixelFormats.Pbgra32);
            frame.Render(page);
            File.WriteAllBytes(output + "-" + step + ".png", Pictures.AsPng(frame));
        }
    }
}
