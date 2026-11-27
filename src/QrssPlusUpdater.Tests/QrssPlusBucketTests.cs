namespace QrssPlusUpdater.Tests;

internal class QrssPlusBucketTests
{
    GrabberCollection GrabberCollection;

    [SetUp]
    public void Setup()
    {
        string csv = """
            T3ST1,T3ST,Band,Name,QTH,http://example.com,https://yavuzceliker.github.io/sample-images/image-1021.jpg
            T3ST2,T3ST,Band,Name,QTH,http://example.com,https://yavuzceliker.github.io/sample-images/image-1021.jpg
            """;

        GrabberCollection = GrabberCollection.FromCsv(csv);
    }

    [Test]
    public async Task Test_Grabbers_Download()
    {
        List<Grab> grabs = await GrabberCollection.DownloadInParallel();

        Assert.That(grabs, Has.Count.EqualTo(2));

        foreach (Grab grab in grabs)
        {
            Assert.That(grab.OriginalData, Has.Length.GreaterThan(100_000));
        }
    }

    [Test]
    public async Task Test_QrssPlusBucket_UpdateGrabberImages()
    {
        List<Grab> grabs = await GrabberCollection.DownloadInParallel();

        QrssPlusBucket bucket = new();
        await bucket.UploadInParallel(grabs);
    }
}
