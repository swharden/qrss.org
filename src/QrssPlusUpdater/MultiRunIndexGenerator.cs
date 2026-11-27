using Amazon.S3;
using Amazon.S3.Model;
using System.Text.Json;

namespace QrssPlusUpdater;

public sealed class MultiRunIndexGenerator(S3BucketCredentials? credentials = null)
{
    private readonly S3BucketCredentials Credentials = credentials ?? S3BucketCredentials.Default;

    public class MultiRunIndex
    {
        public required List<Grabber> Grabbers { get; set; }
        public required Dictionary<string, List<string>> UniqueImageKeysById { get; set; }
    }

    public async Task<MultiRunIndex> GenerateMultiRunIndex(GrabberCollection grabberCollection, CancellationToken ct = default)
    {
        List<RunIndexGenerator.RunIndex> runs = [];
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
                },
                ct);

            foreach (S3Object s3Object in response.S3Objects ?? [])
            {
                if (!s3Object.Key.EndsWith("/index.json", StringComparison.Ordinal))
                    continue;

                using GetObjectResponse indexResponse = await s3Client.GetObjectAsync(
                    Credentials.BucketName,
                    s3Object.Key,
                    ct);

                try
                {
                    RunIndexGenerator.RunIndex? run = await JsonSerializer.DeserializeAsync<RunIndexGenerator.RunIndex>(
                        indexResponse.ResponseStream,
                        cancellationToken: ct)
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
            List<string> distinctImageKeys = runs
                .SelectMany(x => x.Grabs)
                .Where(x => x.GrabberId == grabber.ID)
                .Select(x => x.Image)
                .OfType<QrssPlusBucket.RunGrabImage>()
                .DistinctBy(x => x.Hash)
                .Select(x => x.Full)
                .Order()
                .ToList();

            uniqueImageKeysById[grabber.ID] = distinctImageKeys;
        }

        MultiRunIndex multiRunIndex = new()
        {
            Grabbers = grabberCollection.Grabbers,
            UniqueImageKeysById = uniqueImageKeysById,
        };

        await UploadJson(JsonSerializer.Serialize(multiRunIndex), "index.json", ct);
        return multiRunIndex;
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
}
