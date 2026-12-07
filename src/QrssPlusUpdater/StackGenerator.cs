using Amazon.S3;
using Amazon.S3.Model;
using System.Collections.Concurrent;

namespace QrssPlusUpdater;

/// <summary>
/// Creates a full-resolution average of the most recent unique images for every
/// active grabber and stores it at a fixed key (e.g. stack10/{id}.jpg) that is
/// overwritten on each run.
/// </summary>
public sealed class StackGenerator(S3BucketCredentials? credentials = null)
{
    private readonly S3BucketCredentials Credentials = credentials ?? S3BucketCredentials.Default;

    public class StackReport
    {
        public required string Folder { get; set; }
        public required Dictionary<string, int> ImageCountById { get; set; }
        public required Dictionary<string, string> ErrorsById { get; set; }
        public required TimeSpan Elapsed { get; set; }
    }

    public async Task<StackReport> GenerateStacks(
        MultiRunIndexGenerator.MultiRunIndex multiRunIndex,
        int stackSize = 10,
        CancellationToken ct = default)
    {
        DateTime started = DateTime.UtcNow;
        string folder = $"stack{stackSize}";
        using AmazonS3Client s3Client = Credentials.CreateClient();

        ConcurrentDictionary<string, int> imageCountById = new();
        ConcurrentDictionary<string, string> errorsById = new();

        IEnumerable<MultiRunIndexGenerator.MultiRunIndexGrabber> activeGrabbers = multiRunIndex.GrabbersById.Values
            .Where(x => x.Grabber.Enabled && x.IsActive);

        // Downloads and uploads are I/O-bound, but decoding and averaging are CPU-bound and
        // hold full-resolution buffers. Lambda gets roughly one vCPU per 1.8 GB of memory, so
        // stacking more images than there are cores adds memory pressure without adding speed.
        // Twice as many grabbers as cores are in flight so I/O overlaps with stacking, while the
        // semaphore limits how many stacks are being computed at once.
        int stackConcurrency = Math.Max(1, Environment.ProcessorCount);
        using SemaphoreSlim stackSlots = new(stackConcurrency, stackConcurrency);

        await Parallel.ForEachAsync(
            activeGrabbers,
            new ParallelOptions
            {
                MaxDegreeOfParallelism = stackConcurrency * 2,
                CancellationToken = ct,
            },
            async (grabber, cancellationToken) =>
            {
                string id = grabber.Grabber.ID;
                try
                {
                    // ActiveGrabUrls are unique by hash and ordered oldest to newest.
                    string[] keys = grabber.ActiveGrabUrls
                        .TakeLast(stackSize)
                        .Select(UrlToKey)
                        .ToArray();

                    byte[][] images = await Task.WhenAll(keys.Select(key => DownloadBinary(s3Client, key, cancellationToken)));

                    Imaging.StackResult? stack;
                    await stackSlots.WaitAsync(cancellationToken);
                    try
                    {
                        stack = Imaging.CreateJpegStack(images);
                    }
                    finally
                    {
                        stackSlots.Release();
                    }
                    if (stack is null)
                    {
                        errorsById[id] = "no decodable images";
                        return;
                    }

                    await s3Client.PutObjectAsync(new PutObjectRequest
                    {
                        BucketName = Credentials.BucketName,
                        Key = $"{folder}/{id}.jpg",
                        InputStream = new MemoryStream(stack.JpegBytes, writable: false),
                        ContentType = "image/jpeg",
                        // The key is overwritten every run, so browsers must revalidate.
                        Headers = { CacheControl = "no-cache" },
                    }, cancellationToken);

                    imageCountById[id] = stack.ImageCount;
                }
                catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
                {
                    errorsById[id] = ex.Message;
                }
            });

        return new StackReport()
        {
            Folder = folder,
            ImageCountById = imageCountById.ToDictionary(),
            ErrorsById = errorsById.ToDictionary(),
            Elapsed = DateTime.UtcNow - started,
        };
    }

    private static string UrlToKey(string url)
    {
        string prefix = QrssPlusBucket.BASE_URL + "/";
        return url.StartsWith(prefix, StringComparison.Ordinal)
            ? url[prefix.Length..]
            : throw new InvalidOperationException($"URL is not in the bucket: {url}");
    }

    private async Task<byte[]> DownloadBinary(AmazonS3Client s3Client, string key, CancellationToken ct)
    {
        using GetObjectResponse response = await s3Client.GetObjectAsync(Credentials.BucketName, key, ct);

        // Read straight into an exactly-sized array to avoid MemoryStream growth and copying.
        if (response.ContentLength is > 0 and <= int.MaxValue)
        {
            byte[] bytes = new byte[response.ContentLength];
            await response.ResponseStream.ReadExactlyAsync(bytes, ct);
            return bytes;
        }

        using MemoryStream ms = new();
        await response.ResponseStream.CopyToAsync(ms, ct);
        return ms.ToArray();
    }
}
