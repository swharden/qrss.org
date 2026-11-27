namespace QrssPlusUpdater.Tests;

internal class FullUpdateTests
{
    [Test]
    [Explicit("requires an AWS CLI login")]
    public async Task Test_QrssPlus_FullUpdate()
    {
        await FullRun.Execute(20);
    }
}
