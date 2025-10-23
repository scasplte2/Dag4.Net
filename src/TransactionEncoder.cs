using System.Text;

namespace Dag4.Net;

/// <summary>
/// Internal transaction encoding helpers for native DAG token transfers.
/// Implements custom length-prefixed encoding and Kryo serialization.
/// Not part of the public API; subject to change.
/// </summary>
internal static class TransactionEncoder
{
    /// <summary>
    /// Encode a transaction value into the custom length-prefixed string format.
    /// Based on dag4.js transaction.ts getEncoded() method.
    /// Format: parentCount + source + destination + amount(hex) + parent.hash + parent.ordinal + fee + salt(hex)
    /// </summary>
    internal static string GetEncoded(TransactionValue value)
    {
        ArgumentNullException.ThrowIfNull(value);

        var parts = new List<string>();

        // Parent count (always 2)
        parts.Add("2");

        // Source address
        parts.Add(value.Source.Length.ToString());
        parts.Add(value.Source);

        // Destination address
        parts.Add(value.Destination.Length.ToString());
        parts.Add(value.Destination);

        // Amount (hex)
        var amount = value.Amount.ToString("x");
        parts.Add(amount.Length.ToString());
        parts.Add(amount);

        // Parent hash
        var parentHash = value.Parent.Hash ?? "";
        parts.Add(parentHash.Length.ToString());
        parts.Add(parentHash);

        // Parent ordinal (decimal string)
        var ordinal = value.Parent.Ordinal.ToString();
        parts.Add(ordinal.Length.ToString());
        parts.Add(ordinal);

        // Fee (decimal string)
        var fee = value.Fee.ToString();
        parts.Add(fee.Length.ToString());
        parts.Add(fee);

        // Salt (hex)
        var salt = value.Salt.ToString("x");
        parts.Add(salt.Length.ToString());
        parts.Add(salt);

        return string.Join("", parts);
    }

    /// <summary>
    /// Serialize a message using Kryo-compatible format.
    /// Based on dag4.js tx-encode.ts kryoSerialize() method.
    /// Format: 0x03 [0x01 if setReferences] utf8LengthBytes hexEncodedMessage
    /// </summary>
    /// <param name="message">The message to serialize (will be UTF-8 encoded and hex-encoded)</param>
    /// <param name="setReferences">If true, include 0x01 reference flag (used in v1.0)</param>
    /// <returns>Hex-encoded Kryo serialized message</returns>
    internal static string KryoSerialize(string message, bool setReferences = true)
    {
        ArgumentNullException.ThrowIfNull(message);

        var sb = new StringBuilder();
        sb.Append("03");

        if (setReferences)
        {
            sb.Append("01");
        }

        // UTF8 length encoding
        var utf8Bytes = Encoding.UTF8.GetBytes(message);
        var messageLength = utf8Bytes.Length + 1; // +1 as per dag4.js implementation
        var lengthBytes = Utf8LengthEncode(messageLength);

        foreach (var b in lengthBytes)
        {
            sb.Append(b.ToString("x2"));
        }

        // Hex encode the UTF8 message
        foreach (var b in utf8Bytes)
        {
            sb.Append(b.ToString("x2"));
        }

        return sb.ToString();
    }

    /// <summary>
    /// Encode the length of a string using Kryo variable-length encoding.
    /// Bit 8 denotes UTF8, bit 7 denotes if another byte is present.
    /// Based on dag4.js tx-encode.ts utf8Length() method.
    /// </summary>
    private static byte[] Utf8LengthEncode(int value)
    {
        uint uval = (uint)value;

        if ((uval >> 6) == 0)
        {
            return new byte[] { (byte)(value | 0x80) }; // Set bit 8
        }
        else if ((uval >> 13) == 0)
        {
            return new byte[]
            {
                (byte)(value | 0x40 | 0x80),        // Set bit 7 and 8
                (byte)(uval >> 6)
            };
        }
        else if ((uval >> 20) == 0)
        {
            return new byte[]
            {
                (byte)(value | 0x40 | 0x80),        // Set bit 7 and 8
                (byte)((uval >> 6) | 0x80),         // Set bit 8
                (byte)(uval >> 13)
            };
        }
        else if ((uval >> 27) == 0)
        {
            return new byte[]
            {
                (byte)(value | 0x40 | 0x80),        // Set bit 7 and 8
                (byte)((uval >> 6) | 0x80),         // Set bit 8
                (byte)((uval >> 13) | 0x80),        // Set bit 8
                (byte)(uval >> 20)
            };
        }
        else
        {
            return new byte[]
            {
                (byte)(value | 0x40 | 0x80),        // Set bit 7 and 8
                (byte)((uval >> 6) | 0x80),         // Set bit 8
                (byte)((uval >> 13) | 0x80),        // Set bit 8
                (byte)((uval >> 20) | 0x80),        // Set bit 8
                (byte)(uval >> 27)
            };
        }
    }
}
