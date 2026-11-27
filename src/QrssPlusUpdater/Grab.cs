namespace QrssPlusUpdater;

public class Grab
{
    public required Grabber Grabber { get; set; }
    public required string OriginalFilename { get; set; }
    public required byte[]? OriginalData { get; set; }
    public required int ResponseCode { get; set; }
    public required DateTime DownloadStarted { get; set; }
    public required DateTime DownloadEnded { get; set; }
    public required TimeSpan DownloadTime { get; set; }

    public static async Task<Grab> Download(Grabber grabber, HttpClient httpClient)
    {
        DateTime downloadStarted = DateTime.UtcNow;
        HttpResponseMessage response = await httpClient.GetAsync(grabber.ImageUrl);
        DateTime downloadEnded = DateTime.UtcNow;

        return new Grab()
        {
            Grabber = grabber,
            OriginalFilename = Path.GetFileName(grabber.ImageUrl),
            OriginalData = response.IsSuccessStatusCode ? await response.Content.ReadAsByteArrayAsync() : null,
            ResponseCode = (int)response.StatusCode,
            DownloadStarted = downloadStarted,
            DownloadEnded = downloadEnded,
            DownloadTime = downloadEnded - downloadStarted,
        };
    }
}
