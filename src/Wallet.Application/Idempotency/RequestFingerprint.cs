using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Wallet.Application.Idempotency;

/// <summary>
/// A hash of what the request asked for. If a client reuses a key with a different
/// request, the fingerprints differ and the request is rejected.
/// </summary>
public static class RequestFingerprint
{
    public static string Create(string operation, params object[] parts)
    {
        var values = parts.Select(part => part switch
        {
            // "G29" drops trailing zeros, so 10 and 10.00 give the same fingerprint.
            decimal amount => amount.ToString("G29", CultureInfo.InvariantCulture),
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => part.ToString(),
        });

        var text = operation + "|" + string.Join("|", values);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }
}
