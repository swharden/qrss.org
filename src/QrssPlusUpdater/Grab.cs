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
        byte[]? bytes = null;
        HttpResponseMessage? response = null;
        try
        {
            response = await httpClient.GetAsync(grabber.ImageUrl);
            if (response.IsSuccessStatusCode)
                bytes = await response.Content.ReadAsByteArrayAsync();
        }
        catch
        {
            // do nothing
        }
        DateTime downloadEnded = DateTime.UtcNow;

        return new Grab()
        {
            Grabber = grabber,
            OriginalFilename = Path.GetFileName(grabber.ImageUrl),
            OriginalData = bytes,
            ResponseCode = response is not null ? (int)response.StatusCode : -1,
            DownloadStarted = downloadStarted,
            DownloadEnded = downloadEnded,
            DownloadTime = downloadEnded - downloadStarted,
        };
    }
}
