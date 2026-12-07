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

    /// <summary>
    /// Average images pixel-by-pixel and return the result as a JPEG.
    /// Images must be ordered oldest to newest. The newest decodable image sets
    /// the output dimensions, and images with different dimensions are excluded.
    /// Returns null if no image could be decoded.
    /// </summary>
    public static StackResult? CreateJpegStack(IReadOnlyList<byte[]> imagesOldestFirst, int quality = 85)
    {
        int width = 0;
        int height = 0;
        int[]? sums = null;
        int count = 0;

        for (int i = imagesOldestFirst.Count - 1; i >= 0; i--)
        {
            using SKBitmap? bitmap = DecodeRgba(imagesOldestFirst[i]);
            if (bitmap is null)
                continue;

            if (sums is null)
            {
                width = bitmap.Width;
                height = bitmap.Height;
                sums = new int[width * height * 3];
            }
            else if (bitmap.Width != width || bitmap.Height != height)
            {
                continue;
            }

            ReadOnlySpan<byte> pixels = bitmap.GetPixelSpan();
            int rowBytes = bitmap.RowBytes;
            for (int y = 0; y < height; y++)
            {
                ReadOnlySpan<byte> row = pixels.Slice(y * rowBytes, width * 4);
                int sumOffset = y * width * 3;
                for (int x = 0; x < width; x++)
                {
                    sums[sumOffset + x * 3 + 0] += row[x * 4 + 0];
                    sums[sumOffset + x * 3 + 1] += row[x * 4 + 1];
                    sums[sumOffset + x * 3 + 2] += row[x * 4 + 2];
                }
            }

            count++;
        }

        if (sums is null)
            return null;

        using SKBitmap output = new(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Opaque));
        Span<byte> outPixels = output.GetPixelSpan();
        int outRowBytes = output.RowBytes;
        int half = count / 2;
        for (int y = 0; y < height; y++)
        {
            Span<byte> row = outPixels.Slice(y * outRowBytes, width * 4);
            int sumOffset = y * width * 3;
            for (int x = 0; x < width; x++)
            {
                row[x * 4 + 0] = (byte)((sums[sumOffset + x * 3 + 0] + half) / count);
                row[x * 4 + 1] = (byte)((sums[sumOffset + x * 3 + 1] + half) / count);
                row[x * 4 + 2] = (byte)((sums[sumOffset + x * 3 + 2] + half) / count);
                row[x * 4 + 3] = 255;
            }
        }

        using SKData data = output.Encode(SKEncodedImageFormat.Jpeg, quality);
        return new StackResult(data.ToArray(), count);
    }

    public record StackResult(byte[] JpegBytes, int ImageCount);

    private static SKBitmap? DecodeRgba(byte[] imageBytes)
    {
        SKImageInfo bounds = SKBitmap.DecodeBounds(imageBytes);
        if (bounds.Width <= 0 || bounds.Height <= 0)
            return null;

        SKImageInfo info = new(bounds.Width, bounds.Height, SKColorType.Rgba8888, SKAlphaType.Premul);
        return SKBitmap.Decode(imageBytes, info);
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
