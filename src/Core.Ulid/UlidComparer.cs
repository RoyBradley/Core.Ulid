namespace Core.Ulid;


using System.Globalization;

/// <summary>Compares decoded values. Canonical uppercase text has equivalent ordinal ordering.</summary>
public sealed class UlidComparer : IComparer<Ulid>, IComparer<string>
{
	/// <summary>Gets a shared stateless comparer.</summary>
	public static UlidComparer Instance { get; } = new();

	/// <summary>Compares timestamp then randomness.</summary>
	public int Compare(Ulid x, Ulid y) {
		return x.CompareTo(y);
	}

	/// <summary>Validates non-null inputs and compares decoded values, ordering null first.</summary>
	public int Compare(string? x, string? y) {
		var a = x is null
			? default
			: Ulid.Parse(x, CultureInfo.InvariantCulture);
		var b = y is null
			? default
			: Ulid.Parse(y, CultureInfo.InvariantCulture);
		return x is null ? y is null
				? 0
				: -1 :
			y is null ? 1 : a.CompareTo(b);
	}
}



