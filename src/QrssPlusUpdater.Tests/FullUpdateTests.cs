namespace QrssPlusUpdater.Tests;

internal class FullUpdateTests
{
    [Test]
    [Explicit("requires an AWS CLI login")]
    public async Task Test_QrssPlus_FullUpdate()
    {
        GrabberCollection grabberCollection = await GrabberCollection.DownloadFromGitHub();

        GrabberCollection.DownloadReport dlReport = await grabberCollection.DownloadInParallel(10);
        Console.WriteLine($"Downloaded {dlReport.DownloadCount} grabs in {dlReport.Elapsed.TotalSeconds} sec");

        QrssPlusBucket bucket = new();
        QrssPlusBucket.UploadReport ulReport = await bucket.UploadInParallel(dlReport.Grabs);
        Console.WriteLine($"Uploaded {ulReport.UploadCount} grabs in {ulReport.Elapsed.TotalSeconds} sec");

        QrssPlusBucket.RunIndex runIndex = await bucket.AddRunIndex(grabberCollection, dlReport, ulReport);
        Console.WriteLine($"Created run index {runIndex.IndexJsonUrl}");

        List<string> deletedFolderKeys = await bucket.DeleteOldFolders();
        Console.WriteLine($"Deleted {deletedFolderKeys.Count} old folders");

        QrssPlusBucket.MultiRunIndex multiRunIndex = await bucket.GenerateMultiRunIndex(grabberCollection);
        Console.WriteLine($"Created run index {multiRunIndex.IndexJsonUrl}");
        Console.WriteLine($"Active grabbers: {multiRunIndex.UniqueImageKeysById.Values.Where(x => x.Count > 1).Count()}");
        Console.WriteLine($"Inactive grabbers: {multiRunIndex.UniqueImageKeysById.Values.Where(x => x.Count <= 1).Count()}");
    }
}
