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

        using SKSurface surface = SKSurface.Create(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Opaque));
        SKCanvas canvas = surface.Canvas;

        // Fill the target dimensions directly. This intentionally distorts the
        // source aspect ratio instead of cropping or letterboxing it.
        SKRect dest = new(0, 0, width, height);
        using SKPaint paint = new() { IsAntialias = true };
        // Match ImageJ's direct bilinear resize. Mipmaps prefilter both axes
        // together, which over-blurs details when the horizontal and vertical
        // scale factors differ substantially (as they do for skinny images).
        SKSamplingOptions sampling = new(SKFilterMode.Linear, SKMipmapMode.None);

        using SKImage image = SKImage.FromBitmap(original);
        canvas.DrawImage(image, dest, sampling, paint);

        using SKImage thumb = surface.Snapshot();
        using SKData data = thumb.Encode(SKEncodedImageFormat.Jpeg, quality);
        return data.ToArray();
    }
}
