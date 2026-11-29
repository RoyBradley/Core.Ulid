namespace Core.Ulid.Json;


using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

/// <summary>Serializes ULID values and keys as canonical strings.</summary>
public sealed class UlidJsonConverter : JsonConverter<Ulid>
{
	/// <inheritdoc />
	public override Ulid Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) {
		return reader.TokenType != JsonTokenType.String || !Ulid.TryParse(reader.GetString(), CultureInfo.InvariantCulture, out var value)
			? throw new JsonException("Expected a valid ULID string.")
			: value;
	}

	/// <inheritdoc />
	public override void Write(Utf8JsonWriter writer, Ulid value, JsonSerializerOptions options) {
		writer.WriteStringValue(value.Value);
	}

	/// <inheritdoc />
	public override Ulid ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert,
		JsonSerializerOptions options) {
		return Ulid.TryParse(reader.GetString(), CultureInfo.InvariantCulture, out var value)
			? value
			: throw new JsonException("Invalid ULID key.");
	}

	/// <inheritdoc />
	public override void WriteAsPropertyName(Utf8JsonWriter writer, Ulid value, JsonSerializerOptions options) {
		writer.WritePropertyName(value.Value);
	}
}



