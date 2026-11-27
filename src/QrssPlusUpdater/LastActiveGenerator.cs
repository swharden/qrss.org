using Amazon.S3;
using Amazon.S3.Model;
using System.Net;
using System.Text.Json;

namespace QrssPlusUpdater;

public static class LastActiveGenerator
{
    private const string LAST_ACTIVE_KEY = "last-active.json";

    public class LastActiveIndex
    {
        public required DateTime Updated { get; set; }
        public required Dictionary<string, string?> LastActive { get; set; }
    }

    public static async Task<LastActiveIndex> UpdateLastActiveDocument(MultiRunIndexGenerator.MultiRunIndex multiRunIndex, CancellationToken ct = default)
    {
        S3BucketCredentials credentials = S3BucketCredentials.Default;
        using AmazonS3Client s3Client = credentials.CreateClient();

        Dictionary<string, string?> lastActive = [];
        try
        {
            using GetObjectResponse response = await s3Client.GetObjectAsync(
                credentials.BucketName,
                LAST_ACTIVE_KEY,
                ct);

            LastActiveIndex? existing = await JsonSerializer.DeserializeAsync<LastActiveIndex>(
                response.ResponseStream,
                cancellationToken: ct);

            if (existing is not null)
                lastActive = existing.LastActive;
        }
        catch (AmazonS3Exception ex) when (
            ex.StatusCode == HttpStatusCode.NotFound ||
            string.Equals(ex.ErrorCode, "NoSuchKey", StringComparison.Ordinal))
        {
            // The document is created on the first update.
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException(LAST_ACTIVE_KEY, ex);
        }

        foreach (string id in multiRunIndex.ActiveGrabberIDs)
        {
            lastActive[id] = multiRunIndex.GrabbersById[id].ActiveFolderNames.Last();
        }

        foreach (string id in multiRunIndex.GrabbersById.Keys)
        {
            if (!lastActive.ContainsKey(id))
                lastActive[id] = null;
        }

        LastActiveIndex lastActiveIndex = new()
        {
            Updated = DateTime.UtcNow,
            LastActive = lastActive,
        };

        await s3Client.PutObjectAsync(new PutObjectRequest
        {
            BucketName = credentials.BucketName,
            Key = LAST_ACTIVE_KEY,
            ContentBody = JsonSerializer.Serialize(lastActiveIndex),
            ContentType = "application/json",
        }, ct);

        return lastActiveIndex;
    }
}
