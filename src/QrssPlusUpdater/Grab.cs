using System.Security.Cryptography;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace QrssPlusUpdater;

public class Grab
{
    private static readonly TimeSpan DownloadTimeout = TimeSpan.FromSeconds(10);
    public required Grabber Grabber { get; set; }
    public required string OriginalFilename { get; set; }
    public required byte[]? OriginalData { get; set; }
    public required string? OriginalDataHash { get; set; }
    public required byte[]? ThumbnailBytes { get; set; }
    public required byte[]? SkinnyBytes { get; set; }
    public required string? Error { get; set; }

    private Grab() { }

    private static Grab Success(Grabber grabber, byte[] image, byte[] thumb, byte[] skinny, string hash) => new()
    {
        Grabber = grabber,
        OriginalFilename = Path.GetFileName(grabber.ImageUrl),
        OriginalData = image,
        OriginalDataHash = hash,
        ThumbnailBytes = thumb,
        SkinnyBytes = skinny,
        Error = null,
    };

    private static Grab Fail(Grabber grabber, string error) => new()
    {
        Grabber = grabber,
        OriginalFilename = Path.GetFileName(grabber.ImageUrl),
        OriginalData = null,
        OriginalDataHash = null,
        ThumbnailBytes = null,
        SkinnyBytes = null,
        Error = error,
    };

    public static async Task<Grab> Download(Grabber grabber, HttpClient httpClient, CancellationToken ct = default)
    {
        if (grabber.Enabled == false)
            return Fail(grabber, "grabber disabled");

        try
        {
            using CancellationTokenSource timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(DownloadTimeout);

            using HttpResponseMessage response = await httpClient.GetAsync(
                grabber.ImageUrl,
                HttpCompletionOption.ResponseHeadersRead,
                timeoutCts.Token);
            if (!response.IsSuccessStatusCode)
                return Fail(grabber, $"{(int)response.StatusCode} {response.StatusCode}");

            byte[] imageBytes = await response.Content.ReadAsByteArrayAsync(timeoutCts.Token);
            string hash = Convert.ToHexString(MD5.HashData(imageBytes)).ToLower();
            byte[] thumbnailBytes = Imaging.CreateJpegThumbnail(imageBytes);
            byte[] skinnyBytes = Imaging.CreateJpegSkinny(imageBytes);

            return Success(grabber, imageBytes, thumbnailBytes, skinnyBytes, hash);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            return Fail(grabber, ex.Message);
        }
    }
}
