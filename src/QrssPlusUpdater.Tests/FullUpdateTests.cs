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

        RunIndexGenerator.RunIndex runIndex = await new RunIndexGenerator().AddRunIndex(grabberCollection, dlReport, ulReport);
        Console.WriteLine($"Created run index: {runIndex.FolderName}");

        List<string> deletedFolderKeys = await bucket.DeleteOldFolders();
        Console.WriteLine($"Deleted {deletedFolderKeys.Count} old folders");

        MultiRunIndexGenerator.MultiRunIndex multiRunIndex = await new MultiRunIndexGenerator().GenerateMultiRunIndex(grabberCollection);
        Console.WriteLine($"Created multi-run index:");
        Console.WriteLine($"  Active grabbers: {multiRunIndex.UniqueImageKeysById.Values.Where(x => x.Count > 1).Count()}");
        Console.WriteLine($"  Inactive grabbers: {multiRunIndex.UniqueImageKeysById.Values.Where(x => x.Count <= 1).Count()}");
    }
}
