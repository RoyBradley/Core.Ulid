namespace Core.Ulid;


using System.Globalization;


/// <summary>An immutable ULID. The default value is all zero.</summary>

public readonly record struct Ulid : IComparable<Ulid>, IEquatable<Ulid>, ISpanParsable<Ulid>, ISpanFormattable
{
	internal Ulid(UInt128 bits) {
		Bits = bits;
	}

	internal UInt128 Bits { get; }
	/// <summary>Gets canonical uppercase text.</summary>
	public string Value => Base32Encoder.Format(Bits);

	/// <summary>Gets UTC time; throws ArgumentOutOfRangeException beyond the .NET date range.</summary>
	public DateTimeOffset Timestamp => DateTimeOffset.FromUnixTimeMilliseconds(UnixMilliseconds);

	/// <summary>Gets the full unsigned 48-bit Unix millisecond timestamp.</summary>
	public long UnixMilliseconds => (long)(Bits >> 80);

	/// <summary>Allocates a defensive copy of ten randomness bytes, most significant first.</summary>
	public ReadOnlyMemory<byte> Randomness {
		get {
			var bytes = new byte[10];
			var value = Bits;
			for (var i = 9; i >= 0; i--) {
				bytes[i] = (byte)value;
				value >>= 8;
			}

			return bytes;
		}
	}

	/// <summary>Compares timestamp then randomness.</summary>
	public int CompareTo(Ulid other) {
		return Bits.CompareTo(other.Bits);
	}

	/// <summary>Returns canonical uppercase text.</summary>
	public override string ToString() {
		return Value;
	}

	/// <summary>Returns canonical text. Supports null, empty, G and g formats; ignores the provider.</summary>
	public string ToString(string? format, IFormatProvider? formatProvider) {
		ValidateFormat(format.AsSpan());
		return Value;
	}

	/// <summary>Writes 26 canonical characters. Returns false with zero written for a short destination.</summary>
	/// <exception cref="FormatException">The format is not empty, G or g.</exception>
	public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format = default,
		IFormatProvider? provider = null) {
		ValidateFormat(format);
		return Base32Encoder.TryFormat(Bits, destination, out charsWritten);
	}

	private static void ValidateFormat(ReadOnlySpan<char> format) {
		if (!format.IsEmpty && !(format.Length == 1 && format[0] is 'G' or 'g'))
			throw new FormatException("Only the general (G) ULID format is supported.");
	}

	/// <summary>Parses canonical or ASCII lowercase text; the provider is ignored.</summary>
	static Ulid IParsable<Ulid>.Parse(string s, IFormatProvider? provider) =>
		Parse(s, CultureInfo.InvariantCulture);

	/// <summary>Tries parsing text, returning default on failure; the provider is ignored.</summary>
	static bool IParsable<Ulid>.TryParse(string? s, IFormatProvider? provider, out Ulid result) =>
		TryParse(s, CultureInfo.InvariantCulture, out result);

	/// <summary>Parses text with the string parsing contract; the provider is ignored.</summary>
	public static Ulid Parse(string s, IFormatProvider? provider) => Parse(s);

	/// <summary>Tries parsing text, returning default on failure; the provider is ignored.</summary>
	public static bool TryParse(string? s, IFormatProvider? provider, out Ulid result) => TryParse(s, out result);

	/// <summary>Parses a span, throwing FormatException for malformed input; the provider is ignored.</summary>
	public static Ulid Parse(ReadOnlySpan<char> s, IFormatProvider? provider) =>
		TryParse(s, provider, out var result) ? result : throw new FormatException("Invalid ULID.");

	/// <summary>Parses a span, throwing FormatException for malformed input.</summary>
	public static Ulid Parse(ReadOnlySpan<char> s) => Parse(s, CultureInfo.InvariantCulture);

	/// <summary>Tries parsing a span, returning default on failure.</summary>
	public static bool TryParse(ReadOnlySpan<char> s, out Ulid result) =>
		TryParse(s, CultureInfo.InvariantCulture, out result);

	/// <summary>Tries parsing a span, returning default on failure; the provider is ignored.</summary>
	public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Ulid result) {
		var valid = Base32Encoder.TryDecode(s, out var bits);
		result = new Ulid(bits);
		return valid;
	}

	/// <summary>Parses text; throws ArgumentNullException for null and FormatException for malformed input.</summary>
	public static Ulid Parse(string value) {
		ArgumentNullException.ThrowIfNull(value);
		return TryParse(value, CultureInfo.InvariantCulture, out var ulid)
			? ulid
			: throw new FormatException("Invalid ULID.");
	}

	/// <summary>Parses canonical or ASCII lowercase input, returning default on failure.</summary>
	public static bool TryParse(string? value, out Ulid ulid) {
		var valid = Base32Encoder.TryDecode(value, out var bits);
		ulid = new Ulid(bits);
		return valid;
	}

	/// <summary>Validates the complete format.</summary>
	public static bool IsValid(string? value) {
		return Base32Encoder.TryDecode(value, out _);
	}

	/// <summary>Tests value ordering.</summary>
	public static bool operator <(Ulid left, Ulid right) {
		return left.Bits < right.Bits;
	}

	/// <summary>Tests value ordering.</summary>
	public static bool operator <=(Ulid left, Ulid right) {
		return left.Bits <= right.Bits;
	}

	/// <summary>Tests value ordering.</summary>
	public static bool operator >(Ulid left, Ulid right) {
		return left.Bits > right.Bits;
	}

	/// <summary>Tests value ordering.</summary>
	public static bool operator >=(Ulid left, Ulid right) {
		return left.Bits >= right.Bits;
	}
}



