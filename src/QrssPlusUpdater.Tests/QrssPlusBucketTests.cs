using System.Diagnostics;

namespace QrssPlusUpdater.Tests;

internal class QrssPlusBucketTests
{
    [Test]
    [Explicit("requires an AWS CLI login with access to qrss-plus-bucket")]
    public async Task Test_QrssPlusBucket_UpdateGrabberImages()
    {
        GrabberCollection grabberCollection = await GrabberCollection.DownloadFromGitHub();

        Stopwatch sw = Stopwatch.StartNew();
        List<Grab> grabs = await grabberCollection.DownloadInParallel(limit: 10);
        Console.WriteLine($"Downloaded {grabs.Count} grabs in {sw.Elapsed.TotalSeconds} sec");

        QrssPlusBucket bucket = new();

        sw.Restart();
        await bucket.UploadInParallel(grabs);
        Console.WriteLine($"Uploaded {grabs.Count} grabs in {sw.Elapsed.TotalSeconds} sec");
    }
}
