namespace Core.Ulid;


/// <summary>Produces increasing values per instance in serialized generation order, including clock rollback.</summary>
public sealed class MonotonicUlidGenerator
{
	internal static readonly UInt128 MaxRandomness = ((UInt128)1 << 80) - 1;
	private readonly Func<DateTimeOffset> _clock;
	private readonly Lock _gate = new();
	private readonly Func<UInt128> _random;
	private long _last = -1;
	private UInt128 _randomness;

	/// <summary>Creates a synchronized generator using the system clock and cryptographic randomness.</summary>
	public MonotonicUlidGenerator() : this(TimeProvider.System) { }

	/// <summary>Creates a synchronized generator using the supplied clock and cryptographic randomness.</summary>
	/// <exception cref="ArgumentNullException">The time provider is null.</exception>
	public MonotonicUlidGenerator(TimeProvider timeProvider) {
		ArgumentNullException.ThrowIfNull(timeProvider);
		_clock = timeProvider.GetUtcNow;
		_random = UlidGenerator.RandomBits;
	}

	internal MonotonicUlidGenerator(Func<DateTimeOffset> clock, Func<UInt128> random) {
		_clock = clock;
		_random = random;
	}

	/// <summary>Generates the next value. OverflowException preserves state until the clock advances.</summary>
	public Ulid Next() {
		lock (_gate) {
			var now = _clock().ToUnixTimeMilliseconds();
			if (_last < 0)
				ArgumentOutOfRangeException.ThrowIfNegative(now);
			if (now > _last) {
				var fresh = _random() & MaxRandomness;
				_randomness = fresh;
				_last = now;
			}
			else {
				if (_randomness == MaxRandomness)
					throw new OverflowException("ULID randomness exhausted.");
				_randomness++;
			}

			return UlidGenerator.Create(_last, _randomness);
		}
	}
}



