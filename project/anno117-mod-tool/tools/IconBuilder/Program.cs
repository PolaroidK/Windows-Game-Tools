using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

if (args.Length != 2) throw new ArgumentException("Aufruf: IconBuilder QUELLE.png ZIEL.ico");
var source = BitmapFrame.Create(new Uri(Path.GetFullPath(args[0])), BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
var sizes = new[] { 16, 24, 32, 48, 64, 128, 256 };
var frames = new List<byte[]>();
foreach (int size in sizes)
{
    var visual = new DrawingVisual();
    RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
    using (var drawing = visual.RenderOpen()) drawing.DrawImage(source, new Rect(0, 0, size, size));
    var bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
    bitmap.Render(visual);
    var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
    using var buffer = new MemoryStream(); encoder.Save(buffer); frames.Add(buffer.ToArray());
}
using var output = new BinaryWriter(File.Create(args[1]));
output.Write((ushort)0); output.Write((ushort)1); output.Write((ushort)sizes.Length);
int offset = 6 + sizes.Length * 16;
for (int index = 0; index < sizes.Length; index++)
{
    output.Write((byte)(sizes[index] == 256 ? 0 : sizes[index])); output.Write((byte)(sizes[index] == 256 ? 0 : sizes[index]));
    output.Write((byte)0); output.Write((byte)0); output.Write((ushort)1); output.Write((ushort)32);
    output.Write(frames[index].Length); output.Write(offset); offset += frames[index].Length;
}
foreach (byte[] frame in frames) output.Write(frame);
Console.WriteLine($"ICO mit {sizes.Length} Auflösungen erstellt: {Path.GetFullPath(args[1])}");
