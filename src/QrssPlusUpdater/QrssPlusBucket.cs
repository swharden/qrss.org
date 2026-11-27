using Amazon.S3;
using Amazon.S3.Model;
using System.Collections.Concurrent;
using System.Text.Json;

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

        ConcurrentDictionary<string, string> keysById = new();

        await Parallel.ForEachAsync(
            grabs,
            new ParallelOptions
            {
                MaxDegreeOfParallelism = 8,
                CancellationToken = ct,
            },
            async (grab, cancellationToken) =>
            {
                string? key = await Upload(s3Client, grab, folderName, cancellationToken);
                if (key is not null)
                    keysById.TryAdd(grab.Grabber.ID, key);
            });

        return new UploadReport()
        {
            UploadCount = keysById.Values.Count(x => x is not null),
            Started = started,
            Ended = DateTime.UtcNow,
            Elapsed = DateTime.UtcNow - started,
            KeysById = keysById.ToDictionary(),
        };
    }

    public async Task<string?> Upload(AmazonS3Client s3Client, Grab grab, string folderName, CancellationToken ct = default)
    {
        if (grab.OriginalData is null)
            return null; // do nothing if the grab has no data

        string key = $"grabs/{folderName}/{grab.Grabber.ID}_{grab.OriginalFilename}";

        using var data = new MemoryStream(grab.OriginalData, writable: false);
        await s3Client.PutObjectAsync(new PutObjectRequest
        {
            BucketName = Credentials.BucketName,
            Key = key,
            InputStream = data,
        }, ct);

        return key;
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
        public required int UploadCount { get; set; }
        public required DateTime Started { get; set; }
        public required DateTime Ended { get; set; }
        public required TimeSpan Elapsed { get; set; }
        public required Dictionary<string, string> KeysById { get; set; }
    }

    public async Task UploadLatestGrabsJson(GrabberCollection grabberCollection, QrssPlusBucket.UploadReport ulReport, CancellationToken ct = default)
    {
        List<LatestRecord> records = [];
        foreach (Grabber grabber in grabberCollection.Grabbers)
        {
            string? key = ulReport.KeysById.GetValueOrDefault(grabber.ID);
            string? url = key is null ? null : $"{BASE_URL}/{key}";

            LatestRecord record = new()
            {
                Grabber = grabber,
                LatestImageUrl = url,
            };

            records.Add(record);
        }

        string json = JsonSerializer.Serialize(records);
        await UploadJson(json, "latest.json", ct);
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

    public class LatestRecord()
    {
        public required Grabber Grabber { get; set; }
        public required string? LatestImageUrl { get; set; }
    }
}
