using System.Text.Json;

namespace Wallet.Application.Idempotency;

/// <summary>
/// The saved outcome of a request, so a retry with the same key gets the same answer
/// instead of running the operation twice.
/// </summary>
public sealed class IdempotencyRecord
{
    public const int KeyMaxLength = 100;

    public string Key { get; private set; }
    public string RequestFingerprint { get; private set; }
    public string ResultJson { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    // Used by EF Core when loading from the database.
    private IdempotencyRecord()
    {
        Key = string.Empty;
        RequestFingerprint = string.Empty;
        ResultJson = string.Empty;
    }

    private IdempotencyRecord(string key, string requestFingerprint, string resultJson, DateTimeOffset createdAt)
    {
        Key = key;
        RequestFingerprint = requestFingerprint;
        ResultJson = resultJson;
        CreatedAt = createdAt;
    }

    public static IdempotencyRecord Create<TResult>(string key, string requestFingerprint, TResult result, DateTimeOffset createdAt) =>
        new(key, requestFingerprint, JsonSerializer.Serialize(result), createdAt);

    public TResult ReadResult<TResult>() =>
        JsonSerializer.Deserialize<TResult>(ResultJson)
        ?? throw new InvalidOperationException($"Idempotency record {Key} has an empty result.");
}
