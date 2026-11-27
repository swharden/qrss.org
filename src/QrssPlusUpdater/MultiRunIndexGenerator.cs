using Amazon.S3;
using Amazon.S3.Model;
using System.Text.Json;

namespace QrssPlusUpdater;

public sealed class MultiRunIndexGenerator(S3BucketCredentials? credentials = null)
{
    private readonly S3BucketCredentials Credentials = credentials ?? S3BucketCredentials.Default;

    public class MultiRunIndex
    {
        public DateTime Updated { get; set; } = DateTime.UtcNow;
        public int ActiveCount => GrabbersById.Values.Where(x => x.Grabber.Enabled).Count(x => x.IsActive);
        public int InactiveCount => GrabbersById.Values.Where(x => x.Grabber.Enabled).Count(x => !x.IsActive);
        public int TotalCount => GrabbersById.Values.Count(x => x.Grabber.Enabled);
        public List<string> ActiveGrabberIDs => GrabbersById.Values
            .Where(x => x.Grabber.Enabled)
            .Where(x => x.IsActive)
            .Select(x => x.Grabber.ID)
            .ToList();
        public required Dictionary<string, MultiRunIndexGrabber> GrabbersById { get; set; }
    }

    public class MultiRunIndexGrabber
    {
        public required Grabber Grabber { get; set; }
        public bool IsActive => ActiveGrabUrls.Count > 1;
        public required List<string> ActiveGrabUrls { get; set; }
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

        Dictionary<string, List<string>> activeFolderNames = [];
        foreach (Grabber grabber in grabberCollection.Grabbers)
        {
            activeFolderNames[grabber.ID] = runs
                .SelectMany(x => x.Grabs)
                .Where(x => x.GrabberId == grabber.ID)
                .Select(x => x.Image)
                .OfType<QrssPlusBucket.RunGrabImage>()
                .OrderBy(x => x.Full)
                .DistinctBy(x => x.Hash)
                .Select(x => $"{QrssPlusBucket.BASE_URL}/{x.Full}")
                .ToList();
        }

        Dictionary<string, MultiRunIndexGrabber> grabbersById = [];
        foreach (Grabber grabber in grabberCollection.Grabbers)
        {
            MultiRunIndexGrabber multiRunGrabber = new()
            {
                Grabber = grabber,
                ActiveGrabUrls = activeFolderNames[grabber.ID],
            };
            grabbersById[grabber.ID] = multiRunGrabber;
        }

        MultiRunIndex multiRunIndex = new()
        {
            GrabbersById = grabbersById,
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
