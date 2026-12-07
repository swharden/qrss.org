using SkiaSharp;

namespace QrssPlusUpdater.Tests;

internal class ImagingTests
{
    private static byte[] SolidPng(int width, int height, SKColor color)
    {
        using SKBitmap bitmap = new(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Opaque));
        bitmap.Erase(color);
        using SKData data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    private static SKColor CenterPixel(byte[] jpeg)
    {
        using SKBitmap bitmap = SKBitmap.Decode(jpeg);
        return bitmap.GetPixel(bitmap.Width / 2, bitmap.Height / 2);
    }

    [Test]
    public void Test_Stack_AveragesPixels()
    {
        byte[][] images =
        [
            SolidPng(40, 30, new SKColor(0, 0, 0)),
            SolidPng(40, 30, new SKColor(200, 100, 50)),
        ];

        Imaging.StackResult? stack = Imaging.CreateJpegStack(images);

        Assert.That(stack, Is.Not.Null);
        Assert.That(stack!.ImageCount, Is.EqualTo(2));
        SKColor pixel = CenterPixel(stack.JpegBytes);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(pixel.Red, Is.InRange(95, 105));
            Assert.That(pixel.Green, Is.InRange(45, 55));
            Assert.That(pixel.Blue, Is.InRange(20, 30));
        }
    }

    [Test]
    public void Test_Stack_ExcludesImagesNotMatchingNewestSize()
    {
        byte[][] images =
        [
            SolidPng(20, 20, new SKColor(255, 255, 255)), // oldest, different size
            SolidPng(40, 30, new SKColor(100, 100, 100)),
            SolidPng(40, 30, new SKColor(100, 100, 100)), // newest sets the size
        ];

        Imaging.StackResult? stack = Imaging.CreateJpegStack(images);

        Assert.That(stack, Is.Not.Null);
        Assert.That(stack!.ImageCount, Is.EqualTo(2));
        using SKBitmap bitmap = SKBitmap.Decode(stack.JpegBytes);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(bitmap.Width, Is.EqualTo(40));
            Assert.That(bitmap.Height, Is.EqualTo(30));
            Assert.That(CenterPixel(stack.JpegBytes).Red, Is.InRange(95, 105));
        }
    }

    [Test]
    public void Test_Stack_AveragesManyImagesWithOddWidth()
    {
        // 37 px wide rows are not a multiple of any SIMD width, so the scalar tail is exercised too.
        byte[][] images = Enumerable.Range(0, 10)
            .Select(i => SolidPng(37, 5, new SKColor((byte)(i * 25), 255, 0)))
            .ToArray();

        Imaging.StackResult? stack = Imaging.CreateJpegStack(images);

        Assert.That(stack, Is.Not.Null);
        Assert.That(stack!.ImageCount, Is.EqualTo(10));
        using SKBitmap bitmap = SKBitmap.Decode(stack.JpegBytes);
        using (Assert.EnterMultipleScope())
        {
            foreach (int x in new[] { 0, 18, 36 })
            {
                SKColor pixel = bitmap.GetPixel(x, 2);
                Assert.That(pixel.Red, Is.InRange(107, 118)); // mean of 0..225 step 25 = 112.5
                Assert.That(pixel.Green, Is.InRange(245, 255));
                Assert.That(pixel.Blue, Is.InRange(0, 10));
            }
        }
    }

    [Test]
    public void Test_Stack_SkipsUndecodableImages()
    {
        byte[][] images =
        [
            SolidPng(40, 30, new SKColor(100, 100, 100)),
            [1, 2, 3, 4],
        ];

        Imaging.StackResult? stack = Imaging.CreateJpegStack(images);

        Assert.That(stack, Is.Not.Null);
        Assert.That(stack!.ImageCount, Is.EqualTo(1));
        Assert.That(Imaging.CreateJpegStack([[1, 2, 3]]), Is.Null);
    }
}
