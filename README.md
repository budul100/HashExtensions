# HashExtensions

[![NuGet](https://img.shields.io/nuget/v/budul.HashExtensions.svg)](https://www.nuget.org/packages/budul.HashExtensions) [![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

HashExtensions is a C# library providing flexible and efficient hashing utilities for sequences, collections, and strings. It targets .NET 10.

## Installation

```powershell
dotnet add package budul.HashExtensions
```

Targets `net10.0`.

## Features

- **Sequence Hashing:** Compute hashes for sequences, collections, or arrays, with support for:
  - Order-sensitive, order-insensitive, and direction-insensitive hashing
  - Hashing based on specific properties or multiple properties
- **Static Hash Generation:** Generate fixed-length numeric or alphanumeric hashes from strings or collections of strings. The results are stable across processes, machines, and runs
- **Customizable Hash Length:** Control the length of generated hashes (1 to 12 digits/characters)
- **Optimized Performance:** Single enumeration, span-based hashing, and allocation-free hashing of short strings

## Usage

### Sequence Hashing

Sequence hashes are based on `System.HashCode`. They are consistent within a process, but **not stable across processes**. Do not persist them.

```csharp
using HashExtensions;

// Hash a sequence of objects
int hash = HashExtensions.Extensions.GetSequenceHash(item1, item2, item3);

// Hash a collection with a property selector
int hash = myList.GetSequenceHash(x => x.Id);

// Hash a collection with multiple property selectors
int hash = myList.GetSequenceHash(x => x.Id, x => x.Name);

// Order-insensitive hash (items do not need to be comparable)
int hash = myList.GetSequenceHashOrdered();

// Direction-insensitive hash
int hash = myList.GetSequenceHashDirected();
```

### Static Hash Generation

Static hashes are derived from SHA-256 and always return the same result for the same input.

```csharp
using HashExtensions;

// Numeric hash from strings
ulong numHash = HashExtensions.Extensions.GetStaticHashNumber("foo", "bar");

// Alphanumeric hash from strings
string textHash = HashExtensions.Extensions.GetStaticHashText("foo", "bar");

// Control hash length (1 to 12)
ulong shortHash = "example".GetStaticHashNumber(length: 6);
string shortTextHash = "example".GetStaticHashText(length: 8);
```

Collections of strings are hashed value by value, including the length of each value. `["a\nb"]` and `["a", "b"]` therefore produce different hashes. Null and empty inputs result in `0` (numeric) or an empty string (text).

## API Reference

See [HashExtensions/Extensions.cs](HashExtensions/Extensions.cs) for full documentation and XML comments.

## Migration to 3.0

- Only `net10.0` is supported. Older target frameworks (.NET Standard 2.1, .NET 6/7/8) were dropped.
- The values of `GetStaticHashNumber` and `GetStaticHashText` changed (new hash derivation and collection hashing). Re-calculate stored hashes.
- `GetSequenceHash<T>(params Func<T, object>[])` was removed. It hashed the delegates, not the values.
- `GetSequenceHashOrdered` no longer requires comparable items.

## Build and test

```powershell
dotnet build
dotnet test
```

The tests use xUnit.net v3 on Microsoft.Testing.Platform, the runner is configured in `global.json`.

## License

MIT, see [LICENSE](LICENSE).
