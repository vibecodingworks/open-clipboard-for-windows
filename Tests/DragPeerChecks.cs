using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Threading;
using OpenClipboard.Core;
using OpenClipboard.Platform;

namespace OpenClipboard.Tests;

internal static partial class Program
{
    // Exercise real cross-process OLE proxy/stub marshaling. Use an isolated
    // clipboard as the rendezvous for the very same IDataObject that is
    // passed to DoDragDrop. Never touch the user's station or synthesize input.
    private static string TestStation(Guid id) => "OpenClipboard.Test." + id.ToString("N");
    private const string PeerNote = "OC-WIN-621-Drop\r\n跨应用拖放 🌿";

    private static void CheckDragTransport(Guid stationId)
    {
        using var history = History.Demo([]);
        using var process = Process.GetCurrentProcess();
        var rich = history.Add(Entry.FromText(PeerNote, "web", FormattedHtml("<b>OC-WIN-621-Drop</b><br><i>跨应用拖放 🌿</i>"), null));
        var file = history.Add(new Entry(Clip.FromFiles([@"C:\测试.txt", @"C:\more.txt"], "explorer")));
        byte[] png = Pixels();
        var image = history.Add(new Entry(Clip.FromImage(png, "paint"), png));
        var pdf = history.Add(Entry.FromPdf(SamplePdf(), "reader", PdfData.Apple));
        var last = history.Add(Text("完 · OC-WIN-621"));
        using var worker = new SerialWorker();
        Marshal.ThrowExceptionForHR(OleInitialize(IntPtr.Zero));
        try
        {
            Clip[][] batches = [[rich], [file], [image], [pdf], [rich, image, last]];
            foreach (var batch in batches)
            {
                string kind = batch.Length == 1 ? batch[0].Kind.ToString() : "Illustrated";
                using var provider = DragData.Start(worker, history, batch, false, () => true,
                    (clip, part, page) => worker.Run(() => DragData.ReadAttachment(history, clip, part, page)).GetAwaiter().GetResult());
                Marshal.ThrowExceptionForHR(OleSetClipboard(provider));
                try
                {
                    using var peer = Process.Start(new ProcessStartInfo(process.MainModule.FileName,
                        $"--drag-peer {stationId:N} {kind}") { UseShellExecute = false, CreateNoWindow = true,
                            RedirectStandardOutput = true, RedirectStandardError = true });
                    var output = peer.StandardOutput.ReadToEndAsync();
                    var errors = peer.StandardError.ReadToEndAsync();
                    var timer = Stopwatch.StartNew();
                    while (!peer.HasExited)
                    {
                        if (timer.ElapsedMilliseconds > 8000)
                        {
                            peer.Kill();
                            throw new TimeoutException("OLE provider unresponsive");
                        }
                        Pump();
                        Thread.Sleep(5);
                    }
                    Console.Write(output.GetAwaiter().GetResult());
                    Console.Error.Write(errors.GetAwaiter().GetResult());
                    Check(peer.ExitCode == 0 && provider.Delivered && !provider.Invalidated,
                        "second process consumed " + kind + " through OLE");
                }
                finally { Marshal.ThrowExceptionForHR(OleSetClipboard(null)); }
            }
        }
        finally { OleUninitialize(); }
    }

    private static void ReadFromProvider(Guid stationId, string kind)
    {
        var station = OpenWindowStation(TestStation(stationId), false, 0x37f);
        if (station == IntPtr.Zero || !SetProcessWindowStation(station) || GetProcessWindowStation() != station)
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not open private station");
        var desktop = OpenDesktop("Test", 0, false, 0x1ff);
        if (desktop == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error());
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                if (!SetThreadDesktop(desktop) || GetThreadDesktop(GetCurrentThreadId()) != desktop ||
                    station != GetProcessWindowStation()) throw new Win32Exception(Marshal.GetLastWin32Error());
                Marshal.ThrowExceptionForHR(OleInitialize(IntPtr.Zero));
                try { CheckPeerFormats(kind); }
                finally { OleUninitialize(); }
            }
            catch (Exception e) { error = e; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw new Exception("OLE receiver " + kind, error);
    }

    private static void CheckPeerFormats(string kind)
    {
        Marshal.ThrowExceptionForHR(OleGetClipboard(out var remote));
        try
        {
            Check(Marshal.IsComObject(remote) && SystemClipboard.CanImportDrop(remote), "native proxy offers data");
            var input = SystemClipboard.ImportDrop(remote, "test", new Preferences());
            var wpf = (IDataObject)System.Windows.Clipboard.GetDataObject();
            var wrapped = SystemClipboard.ImportDrop(wpf, "test", new Preferences());
            if (kind == "Text")
                Check(input.Text == PeerNote && wrapped.Text == PeerNote && input.Html != null && wrapped.Html != null, "rich text");
            else if (kind == "Illustrated")
            {
                foreach (var data in new[] { input, wrapped })
                {
                    var content = StyledText.ReadInline(data.Filter(new()).Entries.Single());
                    Check(data.Html != null && data.Rtf != null && data.Text == PeerNote + "\r\n[图片 2 × 1]\r\n完 · OC-WIN-621" &&
                        content.Count == 1 && content.Images[0].Png.SequenceEqual(Pixels()) &&
                        content.Value.Pieces.Any(p => p.Style.Bold && p.Text.Contains("OC-WIN-621-Drop")),
                        "cross-process ordered text and image document via OLE and WPF");
                }
            }
            else if (kind == "Files")
                Check(input.Paths.SequenceEqual(new[] { @"C:\测试.txt", @"C:\more.txt" }) && input.Paths.SequenceEqual(wrapped.Paths), "file order");
            else
            {
                var expected = kind == "Pdf" ? SamplePdf() : Pixels();
                if (kind == "Pdf")
                    Check(input.Filter(new()).Entries.Single().Pdf!.SequenceEqual(expected) &&
                        wrapped.Filter(new()).Entries.Single().Pdf!.SequenceEqual(expected), "cross-process PDF");
                else
                    Check(kind == "Image" && input.Bitmap!.Take(expected.Length).SequenceEqual(expected) &&
                        wrapped.Bitmap!.Take(expected.Length).SequenceEqual(expected), "cross-process PNG");
                var stream = new FORMATETC
                {
                    cfFormat = unchecked((short)SystemClipboard.RegisterClipboardFormat("FileContents")),
                    lindex = 0, tymed = TYMED.TYMED_ISTREAM, dwAspect = DVASPECT.DVASPECT_CONTENT
                };
                remote.GetData(ref stream, out var value);
                try
                {
                    var file = (IStream)Marshal.GetObjectForIUnknown(value.unionmember);
                    try
                    {
                        var bytes = new byte[expected.Length];
                        file.Read(bytes, bytes.Length, IntPtr.Zero);
                        Check(bytes.SequenceEqual(expected), "remote virtual file stream");
                    }
                    finally { Marshal.ReleaseComObject(file); }
                }
                finally { ReleaseStgMedium(ref value); }
            }
            Console.WriteLine("PASS native OLE peer " + kind);
        }
        finally { Marshal.ReleaseComObject(remote); }
    }

    [DllImport("user32", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr OpenWindowStation(string name, bool inherit, uint access);
    [DllImport("user32", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr OpenDesktop(string name, uint flags, bool inherit, uint access);
    [DllImport("ole32")] private static extern int OleInitialize(IntPtr reserved);
    [DllImport("ole32")] private static extern void OleUninitialize();
    [DllImport("ole32")] private static extern int OleGetClipboard([MarshalAs(UnmanagedType.Interface)] out IDataObject data);
    [DllImport("ole32")] private static extern int OleSetClipboard([MarshalAs(UnmanagedType.Interface)] IDataObject? data);
}
