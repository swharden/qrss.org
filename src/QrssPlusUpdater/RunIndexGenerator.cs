using Amazon.S3;
using Amazon.S3.Model;
using System.Text.Json;

namespace QrssPlusUpdater;

public sealed class RunIndexGenerator(S3BucketCredentials? credentials = null)
{
    private readonly S3BucketCredentials Credentials = credentials ?? S3BucketCredentials.Default;

    public class RunIndex
    {
        public required DateTime Started { get; set; }
        public required double DownloadTimeSec { get; set; }
        public required double UploadTimeSec { get; set; }
        public required double TotalTimeSec { get; set; }
        public required string FolderName { get; set; }
        public required string BaseUrl { get; set; }
        public required List<QrssPlusBucket.RunGrab> Grabs { get; set; }
    }

    public async Task<RunIndex> AddRunIndex(
        GrabberCollection grabberCollection,
        GrabberCollection.DownloadReport dlReport,
        QrssPlusBucket.UploadReport ulReport,
        CancellationToken ct = default)
    {
        List<QrssPlusBucket.RunGrab> grabs = [];
        foreach (Grabber grabber in grabberCollection.Grabbers)
        {
            QrssPlusBucket.RunGrab? grabUpload = ulReport.RunGrabsById.GetValueOrDefault(grabber.ID);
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
            BaseUrl = QrssPlusBucket.BASE_URL,
            Grabs = grabs,
        };

        string json = JsonSerializer.Serialize(runIndex);
        await UploadJson(json, $"grabs/{runIndex.FolderName}/index.json", ct);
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
}
