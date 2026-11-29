namespace Core.Ulid;


/// <summary>Extracts timestamps after validating the entire input.</summary>
public static class TimestampDecoder
{
	/// <summary>Returns UTC time; throws ArgumentOutOfRangeException beyond .NET's date range.</summary>
	public static DateTimeOffset GetTimestamp(string ulid) {
		return Ulid.Parse(ulid).Timestamp;
	}

	/// <summary>Returns the full 48-bit timestamp with the exceptions of Ulid.Parse.</summary>
	public static long GetUnixMilliseconds(string ulid) {
		return Ulid.Parse(ulid).UnixMilliseconds;
	}
}



