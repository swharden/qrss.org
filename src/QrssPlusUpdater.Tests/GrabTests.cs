namespace QrssPlusUpdater.Tests;

public class GrabTests
{
    GrabberCollection GrabberCollection;
    readonly HttpClient HttpClient = new();

    [SetUp]
    public void Setup()
    {
        string csvFilePath = "sample-data/grabbers.csv";
        string csv = File.ReadAllText(csvFilePath);
        GrabberCollection = GrabberCollection.FromCsv(csv);
    }

    [Test]
    public async Task Test_Grab_Download()
    {
        string csvLine = "T3ST,T3ST,Band,Name,QTH,http://example.com,https://yavuzceliker.github.io/sample-images/image-1021.jpg";
        Grabber grabber = Grabber.FromCsvLine(csvLine) ?? throw new NullReferenceException();
        Grab grab = await grabber.Download(HttpClient);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(grab.ResponseCode, Is.EqualTo(200));
            Assert.That(grab.OriginalData, Has.Length.GreaterThan(100_000));
        }
    }
}
