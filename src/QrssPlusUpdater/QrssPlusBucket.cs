using Amazon.S3;
using Amazon.S3.Model;
using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using static QrssPlusUpdater.QrssPlusBucket;

namespace QrssPlusUpdater;

public sealed class QrssPlusBucket(S3BucketCredentials? credentials = null)
{
    private const string BASE_URL = "https://qrss-plus-bucket.s3.us-east-2.amazonaws.com";
    private readonly S3BucketCredentials Credentials = credentials ?? S3BucketCredentials.Default;

    public async Task<UploadReport> UploadInParallel(List<Grab> grabs, CancellationToken ct = default)
    {
        DateTime started = DateTime.UtcNow;
        using AmazonS3Client s3Client = Credentials.CreateClient();

        string folderName = DateTime.UtcNow.ToString("yyyy.MM.dd.HH.mm");

        await DeleteExistingFolder(s3Client, folderName, ct);

        ConcurrentDictionary<string, RunGrab> grabsById = new();

        await Parallel.ForEachAsync(
            grabs,
            new ParallelOptions
            {
                MaxDegreeOfParallelism = 8,
                CancellationToken = ct,
            },
            async (grab, cancellationToken) =>
            {
                if (grab.Error is null)
                {
                    RunGrab grabUpload = await Upload(s3Client, grab, folderName, cancellationToken);
                    grabsById.TryAdd(grab.Grabber.ID, grabUpload);
                }
                else
                {
                    RunGrab grabUpload = new()
                    {
                        GrabberId = grab.Grabber.ID,
                        Image = null,
                        Error = grab.Error,
                    };
                    grabsById.TryAdd(grab.Grabber.ID, grabUpload);
                }
            });

        return new UploadReport()
        {
            FolderName = folderName,
            UploadCount = grabsById.Values.Count(x => x is not null),
            Started = started,
            Ended = DateTime.UtcNow,
            Elapsed = DateTime.UtcNow - started,
            RunGrabsById = grabsById.ToDictionary(),
        };
    }

    public async Task<RunGrab> Upload(AmazonS3Client s3Client, Grab grab, string folderName, CancellationToken ct = default)
    {
        if (grab.OriginalData is null)
            throw new NullReferenceException();

        if (grab.ThumbnailData is null)
            throw new NullReferenceException();

        if (grab.OriginalDataHash is null)
            throw new NullReferenceException();

        string imageKey = $"grabs/{folderName}/images/{grab.Grabber.ID}{Path.GetExtension(grab.OriginalFilename)}";
        await UploadBinary(s3Client, imageKey, grab.OriginalData, ct);

        string thumbnailKey = $"grabs/{folderName}/thumbnails/{grab.Grabber.ID}.jpg";
        await UploadBinary(s3Client, thumbnailKey, grab.ThumbnailData, ct);

        RunGrabImage runGrabImage = new()
        {
            Full = imageKey,
            Thumb = thumbnailKey,
            Hash = grab.OriginalDataHash,
        };

        return new RunGrab()
        {
            GrabberId = grab.Grabber.ID,
            Image = runGrabImage,
            Error = null,
        };
    }

    private async Task UploadBinary(AmazonS3Client s3Client, string key, byte[] data, CancellationToken ct)
    {
        using var ms = new MemoryStream(data, writable: false);
        await s3Client.PutObjectAsync(new PutObjectRequest
        {
            BucketName = Credentials.BucketName,
            Key = key,
            InputStream = ms,
        }, ct);
    }

    private async Task DeleteExistingFolder(AmazonS3Client s3Client, string folderName, CancellationToken ct)
    {
        string prefix = $"grabs/{folderName}/";
        string? continuationToken = null;

        do
        {
            ListObjectsV2Response response = await s3Client.ListObjectsV2Async(
                new ListObjectsV2Request
                {
                    BucketName = Credentials.BucketName,
                    Prefix = prefix,
                    ContinuationToken = continuationToken,
                },
                ct);

            if (response.S3Objects?.Count > 0)
            {
                await s3Client.DeleteObjectsAsync(
                    new DeleteObjectsRequest
                    {
                        BucketName = Credentials.BucketName,
                        Objects = response.S3Objects
                            .Select(s3Object => new KeyVersion { Key = s3Object.Key })
                            .ToList(),
                        Quiet = true,
                    },
                    ct);
            }

            continuationToken = response.IsTruncated == true ? response.NextContinuationToken : null;
        }
        while (continuationToken is not null);
    }

    public class UploadReport
    {
        public required string FolderName { get; set; }
        public required int UploadCount { get; set; }
        public required DateTime Started { get; set; }
        public required DateTime Ended { get; set; }
        public required TimeSpan Elapsed { get; set; }
        public required Dictionary<string, RunGrab> RunGrabsById { get; set; }
    }

    public class RunGrab
    {
        public required string GrabberId { get; set; }
        public required RunGrabImage? Image { get; set; }
        public required string? Error { get; set; }
    }
    public class RunGrabImage
    {
        public required string Full { get; set; }
        public required string Hash { get; set; }
        public required string Thumb { get; set; }
    }

    public class RunIndex
    {
        public required DateTime Started { get; set; }
        public required double DownloadTimeSec { get; set; }
        public required double UploadTimeSec { get; set; }
        public required double TotalTimeSec { get; set; }
        public required string FolderName { get; set; }
        public required string BaseUrl { get; set; }
        public required string IndexJsonUrl { get; set; }
        public required List<RunGrab> Grabs { get; set; }
    }

    public class MultiRunIndex
    {
        public required List<Grabber> Grabbers { get; set; }
        public required Dictionary<string, List<string>> UniqueImageKeysById { get; set; }
        public required string IndexJsonUrl { get; set; }
    }

    public async Task<RunIndex> AddRunIndex(GrabberCollection grabberCollection, GrabberCollection.DownloadReport dlReport, QrssPlusBucket.UploadReport ulReport, CancellationToken ct = default)
    {
        List<RunGrab> grabs = [];
        foreach (Grabber grabber in grabberCollection.Grabbers)
        {
            RunGrab? grabUpload = ulReport.RunGrabsById.GetValueOrDefault(grabber.ID);
            if (grabUpload is not null)
                grabs.Add(grabUpload);
        }

        RunIndex runIndex = new()
        {
            Started = dlReport.Started,
            DownloadTimeSec = dlReport.Elapsed.TotalSeconds,
            UploadTimeSec = ulReport.Elapsed.TotalSeconds,
            TotalTimeSec = dlReport.Elapsed.TotalSeconds + ulReport.Elapsed.TotalSeconds,
            FolderName = ulReport.FolderName,
            BaseUrl = BASE_URL,
            IndexJsonUrl = $"{BASE_URL}/{ulReport.FolderName}/index.json",
            Grabs = grabs,
        };

        string json = JsonSerializer.Serialize(runIndex);
        string indexKey = $"grabs/{runIndex.FolderName}/index.json";
        await UploadJson(json, indexKey, ct);

        return runIndex;
    }

    private async Task UploadJson(string json, string key, CancellationToken ct)
    {
        using AmazonS3Client s3Client = Credentials.CreateClient();

        await s3Client.PutObjectAsync(new PutObjectRequest
        {
            BucketName = Credentials.BucketName,
            Key = key,
            ContentBody = json,
            ContentType = "application/json",
        }, ct);
    }

    public async Task<List<string>> DeleteOldFolders(double maxAgeHours = 2)
    {
        List<string> deletedFolderKeys = [];
        if (!double.IsFinite(maxAgeHours) || maxAgeHours < 0)
            throw new ArgumentOutOfRangeException(nameof(maxAgeHours), "Age must be a finite, non-negative number of hours.");

        using AmazonS3Client s3Client = Credentials.CreateClient();
        DateTime cutoffUtc = DateTime.UtcNow.AddHours(-maxAgeHours);
        string? continuationToken = null;

        do
        {
            ListObjectsV2Response response = await s3Client.ListObjectsV2Async(
                new ListObjectsV2Request
                {
                    BucketName = Credentials.BucketName,
                    Prefix = "grabs/",
                    Delimiter = "/",
                    ContinuationToken = continuationToken,
                });

            foreach (string folderPrefix in response.CommonPrefixes ?? [])
            {
                string folderName = folderPrefix["grabs/".Length..].TrimEnd('/');
                if (DateTime.TryParseExact(
                        folderName,
                        "yyyy.MM.dd.HH.mm",
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                        out DateTime folderUtc)
                    && folderUtc < cutoffUtc)
                {
                    await DeleteExistingFolder(s3Client, folderName, CancellationToken.None);
                    deletedFolderKeys.Add(folderPrefix);
                }
            }

            continuationToken = response.IsTruncated == true ? response.NextContinuationToken : null;
        }
        while (continuationToken is not null);

        return deletedFolderKeys;
    }

    public async Task<MultiRunIndex> GenerateMultiRunIndex(GrabberCollection grabberCollection, CancellationToken ct = default)
    {
        List<RunIndex> runs = [];
        using AmazonS3Client s3Client = Credentials.CreateClient();
        string? continuationToken = null;

        do
        {
            ListObjectsV2Response response = await s3Client.ListObjectsV2Async(
                new ListObjectsV2Request
                {
                    BucketName = Credentials.BucketName,
                    Prefix = "grabs/",
                    ContinuationToken = continuationToken,
                });

            foreach (S3Object s3Object in response.S3Objects ?? [])
            {
                if (!s3Object.Key.EndsWith("/index.json", StringComparison.Ordinal))
                    continue;

                using GetObjectResponse indexResponse = await s3Client.GetObjectAsync(
                    Credentials.BucketName,
                    s3Object.Key);

                try
                {
                    RunIndex? run = await JsonSerializer.DeserializeAsync<RunIndex>(indexResponse.ResponseStream, cancellationToken: ct)
                        ?? throw new NullReferenceException(s3Object.Key);
                    runs.Add(run);
                }
                catch (JsonException)
                {
                    throw new InvalidDataException(s3Object.Key);
                }
            }

            continuationToken = response.IsTruncated == true ? response.NextContinuationToken : null;
        }
        while (continuationToken is not null);

        Dictionary<string, List<string>> uniqueImageKeysById = [];
        foreach (Grabber grabber in grabberCollection.Grabbers)
        {
            List<RunGrab> grabs = runs
                .SelectMany(x => x.Grabs)
                .Where(x => x.GrabberId == grabber.ID)
                .ToList();

            List<string> distinctImageKeys = grabs
                .Select(x => x.Image)
                .OfType<RunGrabImage>()
                .DistinctBy(x => x.Hash)
                .Select(x => x.Full)
                .Order()
                .ToList();

            uniqueImageKeysById[grabber.ID] = distinctImageKeys;
        }

        MultiRunIndex multiRunIndex = new()
        {
            Grabbers = grabberCollection.Grabbers,
            IndexJsonUrl = $"{BASE_URL}/index.json",
            UniqueImageKeysById = uniqueImageKeysById,
        };

        string json = JsonSerializer.Serialize(multiRunIndex);
        await UploadJson(json, "index.json", ct);

        return multiRunIndex;
    }
}
