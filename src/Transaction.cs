namespace Dag4.Net;

/// <summary>
/// Transaction reference (parent reference).
/// Uses {hash, ordinal} format.
/// </summary>
public sealed class TransactionReference
{
    public string Hash { get; set; } = "";
    public long Ordinal { get; set; }

    public TransactionReference() { }

    public TransactionReference(string hash, long ordinal)
    {
        Hash = hash ?? "";
        Ordinal = ordinal;
    }
}

/// <summary>
/// Transaction value - the core transaction data that gets encoded and signed.
/// Matches the L1 API format and dag4.js transaction structure.
/// </summary>
public sealed class TransactionValue
{
    public string Source { get; set; } = "";
    public string Destination { get; set; } = "";
    public long Amount { get; set; }
    public long Fee { get; set; }
    public TransactionReference Parent { get; set; } = new();
    public long Salt { get; set; }
}

/// <summary>
/// Signature proof containing public key ID and signature.
/// </summary>
public sealed class SignatureProof
{
    public string Id { get; set; } = "";
    public string Signature { get; set; } = "";
}

/// <summary>
/// Signed Transaction - ready for network submission.
/// This is the format expected by the L1 API and matches dag4.js PostTransaction.
/// Structure: {value: {...}, proofs: [{id, signature}]}
/// </summary>
public sealed class SignedTransaction
{
    public TransactionValue Value { get; set; } = new();
    public List<SignatureProof> Proofs { get; set; } = new();

    /// <summary>
    /// Create a new transaction.
    /// Salt is auto-generated if not provided to ensure minimum hash complexity.
    /// </summary>
    public static SignedTransaction Create(
        string source,
        string destination,
        long amount,
        TransactionReference parent,
        long fee = 0,
        long? salt = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentNullException.ThrowIfNull(parent);

        if (salt == null)
        {
            salt = GenerateSalt();
        }

        return new SignedTransaction
        {
            Value = new TransactionValue
            {
                Source = source,
                Destination = destination,
                Amount = amount,
                Fee = fee,
                Parent = parent,
                Salt = salt.Value
            },
            Proofs = new List<SignatureProof>()
        };
    }

    /// <summary>
    /// Generate a random salt with minimum complexity.
    /// Enforces minimum: Number.MAX_SAFE_INTEGER - 2^48 = 8725724278030335
    /// </summary>
    private static long GenerateSalt()
    {
        const long MinSalt = 9007199254740991L - 281474976710656L; // Number.MAX_SAFE_INTEGER - 2^48
        var randomBytes = new byte[6];
        System.Security.Cryptography.RandomNumberGenerator.Fill(randomBytes);

        long randomValue = 0;
        for (int i = 0; i < 6; i++)
        {
            randomValue = (randomValue << 8) | randomBytes[i];
        }

        return MinSalt + randomValue;
    }
}
