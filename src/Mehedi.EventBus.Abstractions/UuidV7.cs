#if !NET9_0_OR_GREATER
using System.Security.Cryptography;

namespace Mehedi.EventBus;

/// <summary>
/// UUID version 7 (RFC 9562) for targets without <c>Guid.CreateVersion7</c>, which arrived in .NET 9.
/// Same layout as the .NET implementation: 48-bit Unix milliseconds, version 7, 74 random bits, variant 10.
/// </summary>
internal static class UuidV7
{
    public static Guid Create(DateTimeOffset timestamp)
    {
        var unixMs = timestamp.ToUnixTimeMilliseconds();
        if (unixMs < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(timestamp), "UUID v7 needs a time after the Unix epoch.");
        }

        Span<byte> random = stackalloc byte[10];
        RandomNumberGenerator.Fill(random);

        return new Guid(
            (int)(unixMs >> 16),                                                   // time, high 32 bits
            (short)unixMs,                                                         // time, low 16 bits
            (short)(((random[0] << 8 | random[1]) & 0x0FFF) | 0x7000),             // version 7 + rand_a
            (byte)((random[2] & 0x3F) | 0x80),                                     // variant 10 + rand_b
            random[3], random[4], random[5], random[6], random[7], random[8], random[9]);
    }
}
#endif
