namespace Core.Ulid.EntityFrameworkCore;

using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

using Ulid = global::Core.Ulid.Ulid;

/// <summary>Converts ULIDs to text; does not generate IDs. EF Core handles nullable properties.</summary>
public sealed class UlidValueConverter : ValueConverter<Ulid, string>
{
	/// <summary>Creates a converter with default size 26.</summary>
	public UlidValueConverter() : this(null) { }

	/// <summary>Creates a converter with default size 26, overridden by supplied hints.</summary>
	public UlidValueConverter(ConverterMappingHints? mappingHints)
		: base(value => value.ToString(), value => Ulid.Parse(value),
			new ConverterMappingHints(26).With(mappingHints)) { }
}

/// <summary></summary>
public sealed class NullableUlidValueConverter() :
	ValueConverter<Ulid?, string>(id => (id.HasValue
		? id.Value.ToString()
		: null) ?? "",
	value => string.IsNullOrWhiteSpace(value)
		? null
		: Ulid.Parse(value));
