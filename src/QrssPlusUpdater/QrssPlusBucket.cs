using Amazon.S3;
using Amazon.S3.Model;

namespace QrssPlusUpdater;

public sealed class QrssPlusBucket(S3BucketCredentials? credentials = null)
{
    private readonly S3BucketCredentials Credentials = credentials ?? S3BucketCredentials.Default;

    public async Task UploadInParallel(List<Grab> grabs, CancellationToken ct = default)
    {
        using AmazonS3Client s3Client = Credentials.CreateClient();

        string folderName = DateTime.UtcNow.ToString("yyyy.MM.dd.HH.mm");

        await DeleteExistingFolder(s3Client, folderName, ct);

        await Parallel.ForEachAsync(
            grabs.Where(x=>x.OriginalData is not null), // skip grabbers with failed downloads
            new ParallelOptions
            {
                MaxDegreeOfParallelism = 8,
                CancellationToken = ct,
            },
            async (grab, cancellationToken) =>
            {
                await Upload(s3Client, grab, folderName, cancellationToken);
            });
    }

    public async Task Upload(AmazonS3Client s3Client, Grab grab, string folderName, CancellationToken ct = default)
    {
        if (grab.OriginalData is null)
            throw new NullReferenceException("filter-out grabs without data before uploading");

        string filename = Path.GetFileName(grab.OriginalFilename);
        if (string.IsNullOrWhiteSpace(filename))
            throw new ArgumentException("The grab must have a valid original filename.", nameof(grab));

        string key = $"grabs/{folderName}/{grab.Grabber.ID}-{filename}";

        using var data = new MemoryStream(grab.OriginalData, writable: false);
        await s3Client.PutObjectAsync(new PutObjectRequest
        {
            BucketName = Credentials.BucketName,
            Key = key,
            InputStream = data,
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
}
