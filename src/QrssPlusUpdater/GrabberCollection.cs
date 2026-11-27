namespace QrssPlusUpdater;

public class GrabberCollection
{
    public List<Grabber> Grabbers { get; } = [];

    public GrabberCollection(IEnumerable<Grabber> grabbers)
    {
        Grabbers.AddRange(grabbers);
    }

    public static GrabberCollection FromCsv(string csv)
    {
        IEnumerable<Grabber> grabbers = csv.Split("\n").Select(Grabber.FromCsvLine).OfType<Grabber>();
        return new GrabberCollection(grabbers);
    }

    public static async Task<GrabberCollection> FromUrl(string url)
    {
        HttpClient client = new();
        HttpResponseMessage response = await client.GetAsync(url);
        response.EnsureSuccessStatusCode();
        string csv = await response.Content.ReadAsStringAsync();
        return FromCsv(csv);
    }

    public static async Task<GrabberCollection> FromQrssPlusGitHub()
    {
        string url = "https://raw.githubusercontent.com/swharden/QRSSplus/refs/heads/master/grabbers.csv";
        return await FromUrl(url);
    }

    public async Task<List<Grab>> DownloadInParallel(HttpClient? httpClient = null, CancellationToken ct = default)
    {
        httpClient ??= new();
        List<Grab> grabs = [];

        await Parallel.ForEachAsync(
            Grabbers,
            new ParallelOptions
            {
                MaxDegreeOfParallelism = 8,
                CancellationToken = ct,
            },
            async (grabber, ct) =>
            {
                Grab grab = await grabber.Download(httpClient);
                grabs.Add(grab);
            });

        return grabs;
    }
}
