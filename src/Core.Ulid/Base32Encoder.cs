namespace Core.Ulid;

using System.Buffers.Binary;

internal static class Base32Encoder
{
	// Crockford Base32 excludes I, L, O and U; ULIDs use uppercase without padding.
	private const string _alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
	internal static string Encode(ReadOnlySpan<byte> data) {
		return data.Length != 16
			? throw new ArgumentException("Exactly 16 bytes required.", nameof(data))
			: Format(((UInt128)BinaryPrimitives.ReadUInt64BigEndian(data) << 64) | BinaryPrimitives.ReadUInt64BigEndian(data[8..]));
	}
	internal static string Format(UInt128 bits) => string.Create(26, bits, static (chars, value) => TryFormat(value, chars, out _));
	internal static bool TryFormat(UInt128 bits, Span<char> destination, out int charsWritten) {
		charsWritten = 0;
		if (destination.Length < 26)
			return false;
		for (var i = 25; i >= 0; i--) { destination[i] = _alphabet[(int)(bits & 31)]; bits >>= 5; }
		charsWritten = 26;
		return true;
	}
	internal static bool TryDecode(string? value, out UInt128 bits) => TryDecode(value.AsSpan(), out bits);
	internal static bool TryDecode(ReadOnlySpan<char> value, out UInt128 bits) {
		bits = 0;
		if (value.Length != 26 || value[0] is < '0' or > '7')
			return false;
		UInt128 result = 0;
		foreach (var c in value) {
			var upper = c is >= 'a' and <= 'z' ? (char)(c - 32) : c;
			var digit = _alphabet.IndexOf(upper);
			if (digit < 0)
				return false;
			result = (result << 5) | (uint)digit;
		}
		bits = result;
		return true;
	}
	internal static byte[] Decode(string value) {
		ArgumentNullException.ThrowIfNull(value);
		if (!TryDecode(value, out var bits))
			throw new FormatException("Invalid ULID.");
		var bytes = new byte[16];
		BinaryPrimitives.WriteUInt64BigEndian(bytes, (ulong)(bits >> 64));
		BinaryPrimitives.WriteUInt64BigEndian(bytes.AsSpan(8), (ulong)bits);
		return bytes;
	}
}



