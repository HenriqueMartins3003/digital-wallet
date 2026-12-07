namespace Wallet.IntegrationTests;

public class SmokeTests
{
    [Fact]
    public void Test_pipeline_runs() => (1 + 1).ShouldBe(2);
}
