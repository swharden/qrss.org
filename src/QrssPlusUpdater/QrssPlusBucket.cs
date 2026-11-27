namespace QrssPlusUpdater;

public class QrssPlusBucket // TODO: pass in necessary credentials using the constructor
{
    public async Task UploadInParallel(List<Grab> grabs, CancellationToken ct = default)
    {
        DateTime now = DateTime.UtcNow;
        string folderName = "test"; // TODO: make foldername YYYY.MM.DD.HH.MM

        await Parallel.ForEachAsync(
            grabs,
            new ParallelOptions
            {
                MaxDegreeOfParallelism = 8,
                CancellationToken = ct,
            },
            async (grab, ct) =>
            {
                await Upload(grab, folderName);
            });
    }

    public async Task Upload(Grab grab, string folderName)
    {
        if (grab.OriginalData is null)
            return;

        byte[] data = grab.OriginalData;
        string uploadPath = $"/grabs/{folderName}/{grab.OriginalFilename}";

        // TODO: upload the data into a file in the S3 bucket
    }
}
