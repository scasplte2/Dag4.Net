using System.Security.Cryptography;

namespace Dag4.Net;

/// <summary>
/// High-level wallet/address type for Constellation Network (DAG).
/// Construct from a private key or public key, derive the DAG address,
/// and sign/verify data and L0 canonical JSON without managing crypto state.
/// </summary>
public sealed class DagAddress
{
    private readonly byte[]? _privateKey32; // present when constructed from private key
    private readonly PublicKey? _publicKey; // present when constructed from public key

    private DagAddress(byte[]? privateKey32, PublicKey? publicKey)
    {
        _privateKey32 = privateKey32;
        _publicKey = publicKey;
    }

    /// <summary>
    /// Create a wallet from a 32-byte private key hex string (optionally prefixed with 0x).
    /// </summary>
    public static DagAddress FromPrivateKeyHex(string privateKeyHex)
    {
        ArgumentNullException.ThrowIfNull(privateKeyHex);
        var pk = Convert.FromHexString(privateKeyHex.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? privateKeyHex[2..] : privateKeyHex);
        if (pk.Length != 32) throw new ArgumentOutOfRangeException(nameof(privateKeyHex), "Private key must be 32 bytes.");
        return new DagAddress(pk, null);
    }

    /// <summary>
    /// Create a read-only wallet from a 64-byte uncompressed public key hex (X||Y).
    /// </summary>
    public static DagAddress FromPublicKeyHex(string publicKeyHex)
    {
        ArgumentNullException.ThrowIfNull(publicKeyHex);
        var pub = PublicKey.FromHex(publicKeyHex);
        return new DagAddress(null, pub);
    }

    /// <summary>
    /// Create a read-only wallet from 32-byte big-endian coordinates X and Y.
    /// </summary>
    public static DagAddress FromPublicKeyCoordinates(ReadOnlySpan<byte> x32, ReadOnlySpan<byte> y32)
    {
        if (x32.Length != 32 || y32.Length != 32) throw new ArgumentOutOfRangeException("x32/y32", "X and Y must be 32 bytes each");
        var pub = PublicKey.FromCoordinates(x32, y32);
        return new DagAddress(null, pub);
    }

    /// <summary>
    /// Returns the 64-byte uncompressed public key (X||Y) lower-case hex.
    /// </summary>
    public string ToPublicKeyHex()
    {
        if (_publicKey is PublicKey pk) return pk.AsHex();
        if (_privateKey32 is byte[] d)
        {
            using var ecdsa = DagCrypto.CreateSecp256k1FromPrivateKey(d);
            var parms = ecdsa.ExportParameters(false);
            var x = Pad32(parms.Q.X!);
            var y = Pad32(parms.Q.Y!);
            Span<byte> xy = stackalloc byte[64];
            x.CopyTo(xy.Slice(0, 32));
            y.CopyTo(xy.Slice(32, 32));
            return Convert.ToHexString(xy).ToLowerInvariant();
        }
        throw new InvalidOperationException("No key material present");
    }

    /// <summary>
    /// Compute the DAG address for this key material.
    /// </summary>
    /// <remarks>
    /// Computes address as Base58(SHA-256(PKCS8 SubjectPublicKeyInfo(uncompressed public key)))
    /// with checksum-derived leading digit in DAG address format.
    /// </remarks>
    public string ToDagAddress()
    {
        PublicKey pk;
        if (_publicKey is PublicKey pub) pk = pub;
        else if (_privateKey32 is byte[] d)
        {
            using var ecdsa = DagCrypto.CreateSecp256k1FromPrivateKey(d);
            var p = ecdsa.ExportParameters(false);
            var x = Pad32(p.Q.X!);
            var y = Pad32(p.Q.Y!);
            pk = PublicKey.FromCoordinates(x, y);
        }
        else throw new InvalidOperationException("No key material present");

        var xy = pk.AsBytes();
        Span<byte> uncompressed65 = stackalloc byte[65];
        uncompressed65[0] = 0x04;
        xy[..32].CopyTo(uncompressed65.Slice(1, 32));
        xy[32..].CopyTo(uncompressed65.Slice(33, 32));

        var pubHex = Convert.ToHexString(uncompressed65).ToLowerInvariant();
        const string PkcsPrefix = "3056301006072a8648ce3d020106052b8104000a034200";
        var fullHex = PkcsPrefix + pubHex;
        var fullBytes = Convert.FromHexString(fullHex);
        var digest = SHA256.HashData(fullBytes);

        var b58 = Base58.Encode(digest);
        if (b58.Length < 36) throw new InvalidOperationException("Base58 too short");
        var hash36 = b58.Substring(b58.Length - 36, 36);
        var sum = hash36.Where(char.IsDigit).Sum(c => c - '0');
        var checkDigit = sum % 9;
        return $"DAG{checkDigit}{hash36}";
    }

    /// <summary>
    /// dag4.js-style data signing. Produces a DER low-S signature and the associated public key.
    /// The input JSON string is normalized using L0Json.Normalize prior to signing.
    /// </summary>
    public DagDataSignature SignData(string jsonMessage)
    {
        ArgumentNullException.ThrowIfNull(jsonMessage);
        if (_privateKey32 is not byte[] d) throw new InvalidOperationException("This instance was not created with a private key");
        using var ecdsa = DagCrypto.CreateSecp256k1FromPrivateKey(d);
        var der = DagCrypto.SignData(ecdsa, jsonMessage);
        return new DagDataSignature(PublicKey.FromHex(ToPublicKeyHex()), der);
    }

    /// <summary>
    /// Verify a DER signature produced by SignData for the given message.
    /// The signature must be an ASN.1 DER hex string (lower/upper case accepted).
    /// The input JSON string is normalized using L0Json.Normalize prior to verification.
    /// </summary>
    public bool VerifyData(string jsonMessage, string signatureDerHex)
    {
        ArgumentNullException.ThrowIfNull(jsonMessage);
        ArgumentNullException.ThrowIfNull(signatureDerHex);
        if (_publicKey is not PublicKey pk) throw new InvalidOperationException("This instance was not created with a public key");
        using var ecdsa = DagCrypto.CreateEcdsaFromPublicKey(pk);
        return DagCrypto.VerifyData(ecdsa, jsonMessage, DerSignature.FromHex(signatureDerHex));
    }

    /// <summary>
    /// Sign JSON for L0/L1 using the Brotli hashing path and return a DER low-S signature.
    /// The input JSON string is normalized using L0Json.Normalize prior to hashing and signing.
    /// </summary>
    public DerSignature SignL0(string jsonMessage)
    {
        ArgumentNullException.ThrowIfNull(jsonMessage);
        if (_privateKey32 is not byte[] d) throw new InvalidOperationException("This instance was not created with a private key");
        using var ecdsa = DagCrypto.CreateSecp256k1FromPrivateKey(d);
        return DagCrypto.SignL0(ecdsa, jsonMessage);
    }

    /// <summary>
    /// Prepare a native DAG token transaction.
    /// Amount and fee are in DAG units (will be converted to datoshi: 1 DAG = 1e8 datoshi).
    /// Returns a SignedTransaction ready to be signed.
    /// </summary>
    public static SignedTransaction PrepareTransaction(
        string source,
        string destination,
        decimal amount,
        TransactionReference parent,
        decimal fee = 0m)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentNullException.ThrowIfNull(parent);

        if (source == destination)
            throw new ArgumentException("An address cannot send a transaction to itself");

        if (amount < 0.00000001m)
            throw new ArgumentException("Send amount must be greater than or equal to 1e-8 DAG");

        if (fee < 0m)
            throw new ArgumentException("Send fee must be greater than or equal to zero");

        // Convert DAG to datoshi (1 DAG = 1e8 datoshi)
        var amountDatoshi = (long)Math.Floor(amount * 100_000_000m);
        var feeDatoshi = (long)Math.Floor(fee * 100_000_000m);

        return SignedTransaction.Create(source, destination, amountDatoshi, parent, feeDatoshi);
    }

    /// <summary>
    /// Sign a transaction and return the complete signed transaction.
    /// The transaction must have been created via PrepareTransaction.
    /// The signature and public key are added to the transaction's proofs.
    /// </summary>
    public SignedTransaction SignTransaction(SignedTransaction transaction)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        if (_privateKey32 is not byte[] d) throw new InvalidOperationException("This instance was not created with a private key");

        using var ecdsa = DagCrypto.CreateSecp256k1FromPrivateKey(d);
        var signature = DagCrypto.SignTransaction(ecdsa, transaction.Value);

        // Get public key (64-byte X||Y, no 0x04 prefix)
        var publicKeyHex = ToPublicKeyHex();

        // Add signature to transaction proofs
        var proof = new SignatureProof
        {
            Id = publicKeyHex,
            Signature = signature.AsAsn1DerHex()
        };

        transaction.Proofs.Add(proof);

        return transaction;
    }

    private static byte[] Pad32(byte[] v)
    {
        if (v.Length == 32) return v;
        if (v.Length > 32) return v[^32..];
        var outp = new byte[32];
        Buffer.BlockCopy(v, 0, outp, 32 - v.Length, v.Length);
        return outp;
    }
}
