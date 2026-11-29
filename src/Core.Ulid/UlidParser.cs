namespace Core.Ulid;


using System.Globalization;

/// <summary>Provides the parsing contract of Ulid.</summary>
public static class UlidParser
{
	/// <summary>Parses text with the exceptions of Ulid.Parse.</summary>
	public static Ulid Parse(string value) {
		return Ulid.Parse(value, CultureInfo.InvariantCulture);
	}

	/// <summary>Tries parsing, returning default on failure.</summary>
	public static bool TryParse(string? value, out Ulid ulid) {
		return Ulid.TryParse(value, CultureInfo.InvariantCulture, out ulid);
	}
}



