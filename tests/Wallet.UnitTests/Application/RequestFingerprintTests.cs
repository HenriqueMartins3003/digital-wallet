using Wallet.Application.Idempotency;

namespace Wallet.UnitTests.Application;

public class RequestFingerprintTests
{
    private static readonly Guid AccountId = Guid.Parse("0199a1b2-0000-7000-8000-000000000001");

    [Fact]
    public void Same_request_gives_same_fingerprint()
    {
        RequestFingerprint.Create("deposit", AccountId, 10m)
            .ShouldBe(RequestFingerprint.Create("deposit", AccountId, 10m));
    }

    [Fact]
    public void Trailing_zeros_do_not_change_the_fingerprint()
    {
        RequestFingerprint.Create("deposit", AccountId, 10.00m)
            .ShouldBe(RequestFingerprint.Create("deposit", AccountId, 10m));
    }

    [Fact]
    public void Different_amount_gives_different_fingerprint()
    {
        RequestFingerprint.Create("deposit", AccountId, 10m)
            .ShouldNotBe(RequestFingerprint.Create("deposit", AccountId, 10.01m));
    }

    [Fact]
    public void Different_operation_gives_different_fingerprint()
    {
        RequestFingerprint.Create("deposit", AccountId, 10m)
            .ShouldNotBe(RequestFingerprint.Create("withdrawal", AccountId, 10m));
    }
}
