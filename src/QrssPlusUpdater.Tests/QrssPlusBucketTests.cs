namespace QrssPlusUpdater.Tests;

internal class QrssPlusBucketTests
{
    [Test]
    [Explicit("requires an AWS CLI login with access to qrss-plus-bucket")]
    public async Task Test_QrssPlusBucket_UpdateGrabberImages()
    {
        GrabberCollection grabberCollection = await GrabberCollection.DownloadFromGitHub();

        GrabberCollection.DownloadReport dlReport = await grabberCollection.DownloadInParallel(limit: 10);
        Console.WriteLine($"Downloaded {dlReport.DownloadCount} grabs in {dlReport.Elapsed.TotalSeconds} sec");

        QrssPlusBucket bucket = new();
        QrssPlusBucket.UploadReport ulReport = await bucket.UploadInParallel(dlReport.Grabs);
        Console.WriteLine($"Uploaded {ulReport.UploadCount} grabs in {ulReport.Elapsed.TotalSeconds} sec");

        foreach (string key in ulReport.KeysById.Values.OfType<string>())
        {
            Console.WriteLine(key);
        }
    }
}
