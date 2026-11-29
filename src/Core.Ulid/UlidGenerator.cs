namespace Core.Ulid;


using System.Security.Cryptography;

/// <summary>Generates ULIDs with cryptographic randomness, without a monotonic ordering guarantee.</summary>
public static class UlidGenerator
{
	/// <summary>Generates at the current UTC instant.</summary>
	public static Ulid NewUlid() {
		return NewUlid(DateTimeOffset.UtcNow);
	}

	/// <summary>Generates canonical text.</summary>
	public static string NewString() {
		return NewUlid().ToString();
	}

	/// <summary>Generates at the supplied instant, truncating sub-millisecond precision. Rejects pre-epoch instants.</summary>
	public static Ulid NewUlid(DateTimeOffset timestamp) {
		return Create(GetMilliseconds(timestamp), RandomBits());
	}

	private static long GetMilliseconds(DateTimeOffset timestamp) {
		var milliseconds = timestamp.ToUnixTimeMilliseconds();
		ArgumentOutOfRangeException.ThrowIfNegative(milliseconds, nameof(timestamp));
		return milliseconds;
	}

	internal static UInt128 RandomBits() {
		Span<byte> bytes = stackalloc byte[10];
		RandomNumberGenerator.Fill(bytes);
		UInt128 value = 0;
		foreach (var b in bytes)
			value = (value << 8) | b;
		return value;
	}

	internal static Ulid Create(long milliseconds, UInt128 randomness) {
		return new Ulid(((UInt128)milliseconds << 80) | randomness);
	}
}



