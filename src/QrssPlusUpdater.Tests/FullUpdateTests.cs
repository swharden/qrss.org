namespace QrssPlusUpdater.Tests;

internal class FullUpdateTests
{
    [Test]
    [Explicit("requires an AWS CLI login")]
    public async Task Test_QrssPlus_FullUpdate()
    {
        GrabberCollection grabberCollection = await GrabberCollection.DownloadFromGitHub();

        GrabberCollection.DownloadReport dlReport = await grabberCollection.DownloadInParallel(limit: 10);
        Console.WriteLine($"Downloaded {dlReport.DownloadCount} grabs in {dlReport.Elapsed.TotalSeconds} sec");

        QrssPlusBucket bucket = new();
        QrssPlusBucket.UploadReport ulReport = await bucket.UploadInParallel(dlReport.Grabs);
        Console.WriteLine($"Uploaded {ulReport.UploadCount} grabs in {ulReport.Elapsed.TotalSeconds} sec");

        await bucket.UploadLatestGrabsJson(grabberCollection, ulReport);
    }
}
