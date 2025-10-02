# Dag4.Net - .NET SDK for Constellation (DAG)

This is the DAG .NET/C#/F# SDK for Constellation Network.

Dag4.Net provides secure wallet primitives (secp256k1), deterministic JSON normalization (L0Json), and signing helpers for L0 transactions and off-chain data. It is platform-agnostic and works on server, desktop, mobile, and browser (via WASM).

## Signing Methods Overview

In Constellation, there are three distinct modes for signing, depending on whether you’re signing a transaction or arbitrary data (off-chain). Dag4.Net implements methods (2) and (3). Method (1) is documented for completeness and planned separately.

| Purpose | High-level Steps | Notes / Key Differences |
| --- | --- | --- |
| 1. Native value / token transaction | 1) Build transaction object<br>2) Serialize using Kryo (no compression)<br>3) SHA-256 of bytes<br>4) SHA-512 of hex(lower) of that hash<br>5) ECDSA (secp256k1) sign → DER<br>6) Insert `{ publicKey, signature }` into `proofs` | Not implemented in Dag4.Net at this time (Kryo pipeline). |
| 2. Advanced / control transaction types | 1) Normalize object (sort keys, drop nulls) with L0Json<br>2) UTF-8 → Brotli(quality=2, window=22)<br>3) SHA-256 of compressed bytes<br>4) SHA-512 of hex(lower) of that hash<br>5) ECDSA (secp256k1) sign → DER (low-S)<br>6) Insert into `proofs` | Implemented: `DagAddress.SignL0(json)` returns `DerSignature`. |
| 3. Arbitrary data / message signing (off-chain) | 1) Normalize JSON (L0Json)<br>2) Base64 the UTF-8 bytes<br>3) Prefix with "\u0019Constellation Signed Data:\n" + length + "\n" + base64<br>4) SHA-256 → hex(lower) → SHA-512<br>5) ECDSA (secp256k1) sign → DER (low-S) | Implemented: `DagAddress.SignData(json)`; `DagAddress.VerifyData(json, derHex)`. |

### String-Prefix Convention for Data Signing

To prevent ambiguity and avoid signing transactions by mistake, data signing uses:

```
"\u0019Constellation Signed Data:\n" + <len(message)> + "\n" + <message>
```

Dag4.Net applies L0Json normalization to the input JSON, encodes it as UTF-8, base64-encodes that, prefixes with the string above plus length, and then hashes/signs as shown.

## Installation

Add the NuGet package `Dag4.Net`:

```
dotnet add package Dag4.Net
```

Or install it via the NuGet Package Manager Console:
```
Install-Package Dag4.Net
```

## Usage

### Create a key and address

```csharp
using Dag4.Net;

var wallet = DagAddress.FromPrivateKeyHex("0x<32-byte-hex>");
var dag = wallet.ToDagAddress();            // e.g., DAG1...
var publicKeyHex = wallet.ToPublicKeyHex(); // 64-byte X||Y hex (lowercase)
```

### Sign and verify data (dag4.js-style)
```csharp
var json = "{\"hello\":\"world\"}"; // any JSON string

// Signs normalized JSON (via L0Json) and returns key + DER signature
DagDataSignature signed = wallet.SignData(json);

// Verify (also normalizes JSON before hashing)
bool ok = wallet.VerifyData(json, signed.Signature.AsAsn1DerHex());
```

### Sign L0 payloads (Brotli path)
```csharp
var json = "{\"source\":\"...\",\"destination\":\"...\",\"amount\":1}";
DerSignature sig = wallet.SignL0(json);
var sigHex = sig.AsAsn1DerHex();
```

### Normalize arbitrary JSON for L0
```csharp
using System.Text.Json.Nodes;
using Dag4.Net;

var node = JsonNode.Parse(json);
var normalizedNode = L0Json.Normalize(node);         // JsonNode → JsonNode
var normalizedText = L0Json.NormalizeToString(json); // string → string
```

## Public API

- DagAddress
  - `static DagAddress FromPrivateKeyHex(string)`
  - `static DagAddress FromPublicKeyHex(string)`
  - `static DagAddress FromPublicKeyCoordinates(ReadOnlySpan<byte> x32, ReadOnlySpan<byte> y32)`
  - `string ToDagAddress()`
  - `string ToPublicKeyHex()`
  - `DagDataSignature SignData(string jsonMessage)`
  - `bool VerifyData(string jsonMessage, string signatureDerHex)`
  - `DerSignature SignL0(string jsonMessage)`

- Types
  - `PublicKey`: 64-byte X||Y (big-endian)
    - `ReadOnlySpan<byte> AsBytes()`
    - `string AsHex()`
  - `DerSignature`: ASN.1 DER-encoded ECDSA (R,S)
    - `ReadOnlySpan<byte> AsAsn1DerBytes()`
    - `string AsAsn1DerHex()`
  - `DagDataSignature`
    - `PublicKey PublicKey`
    - `DerSignature Signature`

- L0Json
  - `JsonNode? Normalize(JsonNode? node)`
  - `JsonNode? Normalize(string json)`
  - `string? NormalizeToString(JsonNode? node)`
  - `string? NormalizeToString(string json)`

## Notes

- Public key format is uncompressed 64-byte X||Y (lowercase hex when stringified).
- Signatures are ASN.1 DER; signatures produced by this library are normalized to low-S.
- JSON inputs are normalized (sorted object keys, nulls removed, array order preserved) before hashing.
- Kryo signing is not supported in this build.

## License

MIT License
