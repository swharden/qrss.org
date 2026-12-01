using Amazon.S3;
using Amazon.S3.Model;
using System.Collections.Concurrent;
using System.Globalization;

namespace QrssPlusUpdater;

public sealed class QrssPlusBucket(S3BucketCredentials? credentials = null)
{
    public const string BASE_URL = "https://qrss-plus-bucket.s3.us-east-2.amazonaws.com";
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

        if (grab.ThumbnailBytes is null)
            throw new NullReferenceException();

        if (grab.SkinnyBytes is null)
            throw new NullReferenceException();

        if (grab.OriginalDataHash is null)
            throw new NullReferenceException();

        string imageKey = $"grabs/{folderName}/images/{grab.Grabber.ID}{Path.GetExtension(grab.OriginalFilename)}";
        await UploadBinary(s3Client, imageKey, grab.OriginalData, ct);

        string thumbnailKey = $"grabs/{folderName}/thumbnails/{grab.Grabber.ID}.jpg";
        await UploadBinary(s3Client, thumbnailKey, grab.ThumbnailBytes, ct);

        string skinnyKey = $"grabs/{folderName}/skinny/{grab.Grabber.ID}.jpg";
        await UploadBinary(s3Client, skinnyKey, grab.SkinnyBytes, ct);

        RunGrabImage runGrabImage = new()
        {
            Full = imageKey,
            Thumb = thumbnailKey,
            Skinny = skinnyKey,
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
        public required string Skinny { get; set; }
    }

    public async Task<List<string>> DeleteOldFolders(double maxAgeHours = 8)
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

}
