namespace QrssPlusUpdater;

public static class FullRun
{
    public static async Task Execute(int limit = int.MaxValue)
    {
        GrabberCollection grabberCollection = await GrabberCollection.DownloadFromGitHub();

        GrabberCollection.DownloadReport dlReport = await grabberCollection.DownloadInParallel(limit);
        Console.WriteLine($"Downloaded {dlReport.DownloadCount} grabs in {dlReport.Elapsed.TotalSeconds} sec");

        QrssPlusBucket bucket = new();
        QrssPlusBucket.UploadReport ulReport = await bucket.UploadInParallel(dlReport.Grabs);
        Console.WriteLine($"Uploaded {ulReport.UploadCount} grabs in {ulReport.Elapsed.TotalSeconds} sec");

        RunIndexGenerator.RunIndex runIndex = await new RunIndexGenerator().AddRunIndex(grabberCollection, dlReport, ulReport);
        Console.WriteLine($"Created run index: {runIndex.FolderName}");

        List<string> deletedFolderKeys = await bucket.DeleteOldFolders();
        Console.WriteLine($"Deleted {deletedFolderKeys.Count} old folders");

        MultiRunIndexGenerator.MultiRunIndex multiRunIndex = await new MultiRunIndexGenerator().GenerateMultiRunIndex(grabberCollection);
        Console.WriteLine($"Created multi-run index for {multiRunIndex.TotalCount} grabbers");
        Console.WriteLine($"  Active: {multiRunIndex.ActiveCount}");
        Console.WriteLine($"  Inactive: {multiRunIndex.InactiveCount}");

        StackGenerator.StackReport stackReport = await new StackGenerator().GenerateStacks(multiRunIndex, stackSize: 10);
        Console.WriteLine($"Created {stackReport.ImageCountById.Count} {stackReport.Folder} images in {stackReport.Elapsed.TotalSeconds} sec");
        foreach ((string id, string error) in stackReport.ErrorsById)
            Console.WriteLine($"  {stackReport.Folder} failed for {id}: {error}");

        LastActiveGenerator.LastActiveIndex lastActiveIndex = await LastActiveGenerator.UpdateLastActiveDocument(multiRunIndex);
        Console.WriteLine($"Created last active document with {lastActiveIndex.LastActive.Count} records");
    }
}
