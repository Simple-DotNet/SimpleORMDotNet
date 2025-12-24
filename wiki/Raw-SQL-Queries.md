# Raw SQL Queries

SimpleORMDotNet provides two methods for executing raw SQL queries that return entities: `FromSqlRawAsync` and `FromSqlInterpolatedAsync`.

## FromSqlRawAsync

Use this method when you have a raw SQL string and a set of parameters.

```csharp
object[] parameters = new object[] { "Alice", 25 };
List<User> users = await db.Users.FromSqlRawAsync("SELECT * FROM Users WHERE Name = $1 AND Age = $2", parameters);
```

**Parameter placeholders** depend on the database dialect:
- PostgreSQL: `$1`, `$2`, ...
- SQLite: `@p0`, `@p1`, ...
- Other databases: TBD

The source generator automatically maps parameters according to the dialect configured for the `StaticDbContext`.

## FromSqlInterpolatedAsync

This is the recommended way to execute raw SQL queries as it is safer and more readable. It uses C# interpolated strings but converts them to parameterized queries to prevent SQL injection.

```csharp
string name = "Alice";
int age = 25;
List<User> users = await db.Users.FromSqlInterpolatedAsync($"SELECT * FROM Users WHERE Name = {name} AND Age = {age}");
```

The interpolation syntax automatically converts each interpolated expression into a parameter, preserving type safety and SQL injection protection.

## Execution

Raw SQL queries are executed immediately against the database. They return a `List<T>` of entities.
Mapping is performed using the source-generated hydrators, ensuring zero reflection and full AOT compatibility.
