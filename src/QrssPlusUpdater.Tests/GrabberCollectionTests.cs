namespace QrssPlusUpdater.Tests;

public class GrabberCollectionTests
{
    GrabberCollection GrabberCollection;

    [SetUp]
    public void Setup()
    {
        string csvFilePath = "sample-data/grabbers.csv";
        string csv = File.ReadAllText(csvFilePath);
        GrabberCollection = GrabberCollection.FromCsv(csv);
    }

    [Test]
    public void Test_GrabberCollection_ParseCsvLine()
    {
        Grabber grabber1 = GrabberCollection.Grabbers.First();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(grabber1.ID, Is.EqualTo("AA7US"));
            Assert.That(grabber1.Callsign, Is.EqualTo("AA7US"));
            Assert.That(grabber1.Title, Is.EqualTo("Variable band"));
            Assert.That(grabber1.Name, Is.EqualTo("John"));
            Assert.That(grabber1.Location, Is.EqualTo("QTH and state varies"));
            Assert.That(grabber1.WebsiteUrl, Is.EqualTo("http://www.qsl.net/aa7us/"));
            Assert.That(grabber1.ImageUrl, Is.EqualTo("http://www.qsl.net/aa7us/hf3.jpg"));
        }
    }

    [Test]
    public void Test_GrabberCollection_ParseCsv()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(GrabberCollection.Grabbers, Has.Count.EqualTo(177));
            Assert.That(GrabberCollection.Grabbers.Where(x => x.Enabled == false).ToList(), Has.Count.EqualTo(5));
            Assert.That(GrabberCollection.Grabbers.Where(x => x.Enabled == true).ToList(), Has.Count.EqualTo(172));
        }
    }

    [Test]
    public void Test_GrabberCollection_Validate()
    {
        foreach (Grabber grabber in GrabberCollection.Grabbers)
        {
            Assert.That(grabber.Validate(), Is.Null, grabber.ID);
        }
    }
}
