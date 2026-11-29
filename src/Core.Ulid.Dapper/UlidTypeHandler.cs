namespace Core.Ulid.Dapper;

using System.Data;

using global::Dapper;

/// <summary>Stores ULIDs as canonical 26-character strings. Register at startup with SqlMapper.AddTypeHandler.</summary>
public sealed class UlidTypeHandler : SqlMapper.TypeHandler<Ulid>
{
	/// <inheritdoc />
	public override Ulid Parse(object value) =>
		value is string text && Ulid.TryParse(text, out var result)
			? result
			: throw new DataException("Expected a valid ULID string.");

	/// <inheritdoc />
	public override void SetValue(IDbDataParameter parameter, Ulid value) {
		ArgumentNullException.ThrowIfNull(parameter);
		parameter.DbType = DbType.AnsiString;
		parameter.Size = 26;
		parameter.Value = value.ToString();
	}
}
