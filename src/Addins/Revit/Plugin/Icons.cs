using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Addins.Revit;

internal static class Icons
{
    /// <summary>Yan yana iki sütun: cetvel ve model.</summary>
    public static BitmapSource Compare(int size)
    {
        var (olive, gold) = (new SolidColorBrush(Color.FromRgb(0x56, 0x69, 0x3a)), new SolidColorBrush(Color.FromRgb(0xc9, 0xa8, 0x4c)));
        var visual = new DrawingVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.PushTransform(new ScaleTransform(size / 16.0, size / 16.0));
            drawing.DrawRectangle(olive, null, new Rect(2, 2, 5, 12));
            drawing.DrawRectangle(gold, null, new Rect(9, 6, 5, 8));
        }
        var bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return bitmap;
    }
}
