using System.Security.Cryptography;

namespace Mehedi.EventBus;

/// <summary>Creates UUID version 7 values on every target framework.</summary>
internal static class Uuid7
{
    /// <summary>A UUID version 7 (RFC 9562) for <paramref name="timestamp"/>: sortable by creation time.</summary>
    public static Guid Create(DateTimeOffset timestamp)
    {
#if NET9_0_OR_GREATER
        return Guid.CreateVersion7(timestamp);
#else
        // Same layout as Guid.CreateVersion7 in .NET 9: 48-bit Unix milliseconds, version 7, RFC variant, random rest.
        var milliseconds = timestamp.ToUnixTimeMilliseconds();
        ArgumentOutOfRangeException.ThrowIfNegative(milliseconds, nameof(timestamp));

        Span<byte> random = stackalloc byte[10];
        RandomNumberGenerator.Fill(random);

        return new Guid(
            (int)(milliseconds >> 16),
            (short)milliseconds,
            (short)(0x7000 | ((random[0] & 0x0F) << 8) | random[1]),
            (byte)(0x80 | (random[2] & 0x3F)),
            random[3], random[4], random[5], random[6], random[7], random[8], random[9]);
#endif
    }
}
