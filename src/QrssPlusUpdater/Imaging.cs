using SkiaSharp;

namespace QrssPlusUpdater;

public class Imaging
{
    public static byte[] CreateJpegThumbnail(byte[] imageBytes)
    {
        return Resize(imageBytes, 150, 100, 85);
    }

    public static byte[] CreateJpegSkinny(byte[] imageBytes)
    {
        return Resize(imageBytes, 25, 500, 85);
    }

    private static byte[] Resize(byte[] imageBytes, int width, int height, int quality)
    {
        using SKBitmap original = SKBitmap.Decode(imageBytes)
            ?? throw new InvalidDataException("Could not decode image data.");

        // Scale the entire image to fit within the target while preserving its aspect ratio.
        float scale = Math.Min((float)width / original.Width, (float)height / original.Height);
        float scaledW = original.Width * scale;
        float scaledH = original.Height * scale;
        float offsetX = (width - scaledW) / 2f;
        float offsetY = (height - scaledH) / 2f;

        using SKSurface surface = SKSurface.Create(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Opaque));
        SKCanvas canvas = surface.Canvas;

        SKRect dest = new(offsetX, offsetY, offsetX + scaledW, offsetY + scaledH);
        using SKPaint paint = new() { IsAntialias = true };
        SKSamplingOptions sampling = new(SKFilterMode.Linear, SKMipmapMode.Linear);

        using SKImage image = SKImage.FromBitmap(original);
        canvas.DrawImage(image, dest, sampling, paint);

        using SKImage thumb = surface.Snapshot();
        using SKData data = thumb.Encode(SKEncodedImageFormat.Jpeg, quality);
        return data.ToArray();
    }
}
