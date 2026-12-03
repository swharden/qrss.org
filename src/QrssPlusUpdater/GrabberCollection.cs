namespace QrssPlusUpdater;

public class GrabberCollection
{
    public List<Grabber> Grabbers { get; } = [];

    public GrabberCollection(IEnumerable<Grabber> grabbers)
    {
        HashSet<string> ids = [];
        foreach (Grabber grabber in grabbers)
        {
            if (ids.Contains(grabber.ID))
                throw new InvalidOperationException($"Duplicate grabber ID: {grabbers}");
            ids.Add(grabber.ID);
        }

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

    public static async Task<GrabberCollection> DownloadFromGitHub()
    {
        string url = "https://raw.githubusercontent.com/swharden/QRSSplus/refs/heads/master/grabbers.csv";
        return await FromUrl(url);
    }

    public async Task<DownloadReport> DownloadInParallel(int limit = int.MaxValue, HttpClient? httpClient = null, CancellationToken ct = default)
    {
        httpClient ??= new();
        System.Collections.Concurrent.ConcurrentBag<Grab> grabs = [];

        DateTime started = DateTime.UtcNow;
        await Parallel.ForEachAsync(
            Grabbers.Take(limit),
            new ParallelOptions
            {
                MaxDegreeOfParallelism = 32,
                CancellationToken = ct,
            },
            async (grabber, ct) =>
            {
                Grab grab = await grabber.Download(httpClient, ct);
                grabs.Add(grab);
            });

        List<Grab> completedGrabs = grabs.ToList();

        return new DownloadReport()
        {
            Grabs = completedGrabs,
            DownloadCount = completedGrabs.Count(x => x.OriginalData is not null),
            Started = started,
            Ended = DateTime.UtcNow,
            Elapsed = DateTime.UtcNow - started,
        };
    }


    public class DownloadReport
    {
        public required List<Grab> Grabs { get; set; }
        public required int DownloadCount { get; set; }
        public required DateTime Started { get; set; }
        public required DateTime Ended { get; set; }
        public required TimeSpan Elapsed { get; set; }
    }
}
