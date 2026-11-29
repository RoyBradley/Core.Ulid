# Core.Ulid

Standalone .NET 10 packages for canonical ULIDs and optional integrations.

| Package | Purpose |
| --- | --- |
| Core.Ulid | Immutable ULIDs, parsing, formatting, timestamps and monotonic generation |
| Core.Ulid.EntityFrameworkCore | EF Core converter for 26-character text columns |
| Core.Ulid.Dapper | Dapper type handler for 26-character text columns |
| Core.Ulid.MongoDB | MongoDB BSON string serializer |
| Core.Ulid.Json | System.Text.Json converter for values and dictionary keys |

Each integration references the core library and only its own dependencies.

## Core

```csharp
using Core.Ulid;
using UlidValue = Core.Ulid.Ulid;

var id = UlidGenerator.NewUlid();
var parsed = UlidValue.Parse(id.ToString());
var generator = new MonotonicUlidGenerator();
var next = generator.Next();
```

The default value is the all-zero ULID. Text is uppercase Crockford Base32.
Parsing accepts ASCII lowercase and rejects ambiguous characters and overflow.
Monotonic ordering is guaranteed per generator instance.

## Entity Framework Core

```csharp
using Core.Ulid.EntityFrameworkCore;

modelBuilder.Entity<Order>().Property(x => x.Id)
    .HasConversion<UlidValueConverter>()
    .HasMaxLength(26)
    .IsUnicode(false);
```

Assign IDs in application code; the converter does not generate them. EF handles
nullable properties. Use an ordinal/binary database collation when stored text
ordering must match ULID ordering.

## Dapper

Register once at startup, before executing queries:

```csharp
Dapper.SqlMapper.AddTypeHandler(new Core.Ulid.Dapper.UlidTypeHandler());
```

Use ULIDs as parameters and mapped properties. The handler writes ANSI text of
length 26. Dapper also uses it for nullable ULIDs.

## MongoDB

Register before document serializers or mappings are first used:

```csharp
MongoDB.Bson.Serialization.BsonSerializer.RegisterSerializer(
    new Core.Ulid.MongoDB.UlidSerializer());
```

Values, including document IDs, are stored as BSON strings. Assign IDs in your
application; the serializer does not generate IDs or convert them to ObjectId.
The driver's nullable serializer handles nullable properties.

## System.Text.Json

```csharp
var options = new System.Text.Json.JsonSerializerOptions();
options.Converters.Add(new Core.Ulid.Json.UlidJsonConverter());
var json = System.Text.Json.JsonSerializer.Serialize(id, options);
```

Use these options for serialization and deserialization. Nullable values and
dictionary keys are supported.

## Migration

Folders, project filenames, assemblies, package IDs, and namespaces use the
Core.Ulid prefix. Update old ainvora references and imports. The value type is
Core.Ulid.Ulid; use a type alias if needed to avoid namespace/type ambiguity.
The EF converter is in Core.Ulid.EntityFrameworkCore.
JSON conversion has moved out of core: reference Core.Ulid.Json and explicitly
register its converter. The value type no longer has a JSON converter attribute.

## Build, test and pack

Install the .NET 10 SDK, then run:

```shell
dotnet restore Core.Ulid.slnx --configfile NuGet.Config
dotnet build Core.Ulid.slnx -c Release --no-restore
dotnet test Core.Ulid.slnx -c Release --no-build
dotnet pack Core.Ulid.slnx -c Release --no-build -o artifacts/packages
```

This produces five local packages without publishing them. Public-feed package
name availability and ownership have not been confirmed.
