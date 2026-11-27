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

        // TODO: delete this folder if it already exists in S3

        await Parallel.ForEachAsync(
            grabs,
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
        ArgumentNullException.ThrowIfNull(grab);
        ArgumentException.ThrowIfNullOrWhiteSpace(folderName);

        if (grab.OriginalData is null)
            return;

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
}
