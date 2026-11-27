using System.Diagnostics;

namespace QrssPlusUpdater;

public class Grab
{
    public required Grabber Grabber { get; set; }
    public required string OriginalFilename { get; set; }
    public required byte[]? OriginalData { get; set; }
    public required int ResponseCode { get; set; }
    public required TimeSpan ResponseTime { get; set; }

    public static async Task<Grab> Download(Grabber grabber, HttpClient httpClient)
    {
        Stopwatch sw = Stopwatch.StartNew();
        HttpResponseMessage response = await httpClient.GetAsync(grabber.ImageUrl);
        sw.Stop();

        return new Grab()
        {
            Grabber = grabber,
            OriginalFilename = Path.GetFileName(grabber.ImageUrl),
            OriginalData = response.IsSuccessStatusCode ? await response.Content.ReadAsByteArrayAsync() : null,
            ResponseCode = (int)response.StatusCode,
            ResponseTime = sw.Elapsed,
        };
    }
}
