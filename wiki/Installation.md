# Installation

SimpleORMDotNet is distributed as a NuGet package that includes both the core library and the source generator.

## Prerequisites

- .NET 10.0 SDK or newer.
- For Native AOT, ensure your project is configured with `<PublishAot>true</PublishAot>`.

## Adding the Package

```bash
dotnet add package SimpleORMDotNet
```

Since the library is dependency-free, you don't need to install any database drivers like `Npgsql` or `Microsoft.Data.Sqlite`.
