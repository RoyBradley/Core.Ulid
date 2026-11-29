namespace Core.Ulid.MongoDB;


using System.Globalization;

using global::MongoDB.Bson;
using global::MongoDB.Bson.Serialization;
using global::MongoDB.Bson.Serialization.Serializers;

/// <summary>Stores ULIDs as BSON strings. Register before mapping documents.</summary>
public sealed class UlidSerializer : SerializerBase<Ulid>
{
	/// <inheritdoc />
	public override Ulid Deserialize(BsonDeserializationContext context, BsonDeserializationArgs args) {
		return context.Reader.GetCurrentBsonType() != BsonType.String
			? throw new BsonSerializationException("Expected a BSON string containing a ULID.")
			: Ulid.TryParse(context.Reader.ReadString(), CultureInfo.InvariantCulture, out var value)
			? value
			: throw new BsonSerializationException("Invalid ULID string.");
	}

	/// <inheritdoc />
	public override void Serialize(BsonSerializationContext context, BsonSerializationArgs args, Ulid value) =>
		context.Writer.WriteString(value.ToString());
}
