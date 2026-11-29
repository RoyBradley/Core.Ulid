using System.Data;
using System.Text.Json;
using Core.Ulid;
using Core.Ulid.Dapper;
using Core.Ulid.EntityFrameworkCore;
using Core.Ulid.Json;
using Core.Ulid.MongoDB;
using Dapper;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using Xunit;
using Id = Core.Ulid.Ulid;

namespace Core.Ulid.Tests;

public class IntegrationTests
{
    private const string Text = "01ARZ3NDEKTSV4RRFFQ69G5FAV";
    private static readonly Id Value = Id.Parse(Text);

    [Theory]
    [InlineData("00000000000000000000000000")]
    [InlineData(Text)]
    [InlineData("7ZZZZZZZZZZZZZZZZZZZZZZZZZ")]
    public void CanonicalValuesRoundTrip(string text)
    {
        Assert.Equal(text, Id.Parse(text.ToLowerInvariant()).ToString());
        Span<char> buffer = stackalloc char[26];
        Assert.True(Id.Parse(text).TryFormat(buffer, out var written));
        Assert.Equal(26, written);
        Assert.Equal(text, buffer.ToString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("8ZZZZZZZZZZZZZZZZZZZZZZZZZ")]
    [InlineData("01ARZ3NDEKTSV4RRFFQ69G5FAI")]
    public void InvalidValuesAreRejected(string? text)
    {
        Assert.False(Id.TryParse(text, out var value));
        Assert.Equal(default, value);
    }

    [Fact]
    public void MonotonicGeneratorHandlesClockRollbackAndOverflow()
    {
        long milliseconds = 10;
        var generator = new MonotonicUlidGenerator(
            () => DateTimeOffset.FromUnixTimeMilliseconds(milliseconds), () => 0);
        var first = generator.Next();
        milliseconds = 9;
        Assert.True(generator.Next() > first);
        var exhausted = new MonotonicUlidGenerator(
            () => DateTimeOffset.FromUnixTimeMilliseconds(milliseconds),
            () => MonotonicUlidGenerator.MaxRandomness);
        var last = exhausted.Next();
        Assert.Throws<OverflowException>(() => exhausted.Next());
        milliseconds++;
        Assert.True(exhausted.Next() > last);
    }

    private static JsonSerializerOptions JsonOptions()
    {
        var options = new JsonSerializerOptions();
        options.Converters.Add(new UlidJsonConverter());
        return options;
    }

    [Fact]
    public void JsonRoundTripsValuesNullableValuesAndKeys()
    {
        var options = JsonOptions();
        Assert.Equal("\"" + Text + "\"", JsonSerializer.Serialize(Value, options));
        Assert.Equal(Value, JsonSerializer.Deserialize<Id>("\"" + Text.ToLowerInvariant() + "\"", options));
        Assert.Null(JsonSerializer.Deserialize<Id?>("null", options));
        Assert.Equal(Value, JsonSerializer.Deserialize<Id?>(JsonSerializer.Serialize<Id?>(Value, options), options));
        var dictionary = new Dictionary<Id, int> { [Value] = 42 };
        Assert.Equal(42, JsonSerializer.Deserialize<Dictionary<Id, int>>(JsonSerializer.Serialize(dictionary, options), options)![Value]);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("123")]
    [InlineData("\"invalid\"")]
    [InlineData("{}")]
    public void JsonRejectsInvalidValues(string json) =>
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Id>(json, JsonOptions()));

    [Fact]
    public void DapperRoundTripsParametersAndNullableProperties()
    {
        SqlMapper.AddTypeHandler(new UlidTypeHandler());
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        connection.Execute("CREATE TABLE Items (Id TEXT NOT NULL, Optional TEXT NULL)");
        connection.Execute("INSERT INTO Items VALUES (@Id, @Optional)", new Row { Id = Value });
        var row = connection.QuerySingle<Row>("SELECT * FROM Items WHERE Id = @Id", new { Id = Value });
        Assert.Equal(Value, row.Id);
        Assert.Null(row.Optional);
        connection.Execute("UPDATE Items SET Optional = @Optional", new { Optional = (Id?)Value });
        Assert.Equal(Value, connection.QuerySingle<Row>("SELECT * FROM Items").Optional);
        Assert.Equal(Text, connection.QuerySingle<string>("SELECT Id FROM Items"));
        var parameter = new SqliteParameter();
        new UlidTypeHandler().SetValue(parameter, Value);
        Assert.Equal(DbType.AnsiString, parameter.DbType);
        Assert.Equal(26, parameter.Size);
        Assert.Throws<DataException>(() => new UlidTypeHandler().Parse("bad"));
    }

    [Fact]
    public void EntityFrameworkRoundTripsAndQueriesNullableProperties()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        using var context = new TestContext(new DbContextOptionsBuilder<TestContext>().UseSqlite(connection).Options);
        context.Database.EnsureCreated();
        context.Add(new Row { Id = Value, Optional = Value });
        context.SaveChanges();
        context.ChangeTracker.Clear();
        var row = context.Set<Row>().Single(x => x.Id == Value);
        Assert.Equal(Value, row.Optional);
        row.Optional = null;
        context.SaveChanges();
        context.ChangeTracker.Clear();
        Assert.Null(context.Set<Row>().Single().Optional);
        Assert.Equal(Text, connection.QuerySingle<string>("SELECT Id FROM Items"));
    }

    static IntegrationTests() => BsonSerializer.RegisterSerializer(new UlidSerializer());

    [Fact]
    public void MongoRoundTripsStringIdsAndNullableValues()
    {
        var document = new Row { Id = Value, Optional = Value }.ToBsonDocument();
        Assert.Equal(Text, document["_id"].AsString);
        var row = BsonSerializer.Deserialize<Row>(document);
        Assert.Equal(Value, row.Id);
        Assert.Equal(Value, row.Optional);
        document["Optional"] = BsonNull.Value;
        Assert.Null(BsonSerializer.Deserialize<Row>(document).Optional);
        document["_id"] = Text.ToLowerInvariant();
        Assert.Equal(Value, BsonSerializer.Deserialize<Row>(document).Id);
    }

    [Theory]
    [InlineData("invalid")]
    [InlineData("8ZZZZZZZZZZZZZZZZZZZZZZZZZ")]
    public void MongoRejectsInvalidStrings(string text) =>
        Assert.Throws<FormatException>(() => BsonSerializer.Deserialize<Row>(new BsonDocument("_id", text)));

    [Fact]
    public void MongoRejectsNonStrings() =>
        Assert.Throws<FormatException>(() => BsonSerializer.Deserialize<Row>(new BsonDocument("_id", 123)));

    public class Row
    {
        public Id Id { get; set; }
        public Id? Optional { get; set; }
    }

    private sealed class TestContext(DbContextOptions<TestContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Row>().ToTable("Items");
            modelBuilder.Entity<Row>().Property(x => x.Id).HasConversion<UlidValueConverter>().ValueGeneratedNever();
            modelBuilder.Entity<Row>().Property(x => x.Optional).HasConversion<UlidValueConverter>();
        }
    }
}
