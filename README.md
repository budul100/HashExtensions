# HashExtensions

[![License](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE) [![NuGet](https://img.shields.io/nuget/v/budul.HashExtensions.svg)](https://www.nuget.org/packages/budul.HashExtensions/)

HashExtensions is a C# library providing advanced, flexible, and efficient hashing utilities for sequences, collections, and strings. It is designed for .NET Standard 2.1 and .NET 6/7/8, making it compatible with a wide range of modern .NET applications.

## Features

- **Sequence Hashing:** Compute hashes for sequences, collections, or arrays, with support for:
  - Order-sensitive, order-insensitive, and direction-insensitive hashing
  - Hashing based on specific properties or multiple properties
- **Static Hash Generation:** Generate fixed-length numeric or alphanumeric hashes from strings or collections of strings
- **Customizable Hash Length:** Control the length of generated hashes (1–12 digits/characters)
- **Optimized Performance:** Uses precomputed values and efficient algorithms for fast hash calculation

## Installation

Add the source file to your project or build as a class library and reference it.

## Usage

### Sequence Hashing

```csharp
using HashExtensions;

// Hash a sequence of objects 
int hash = Extensions.GetSequenceHash(item1, item2, item3);

// Hash a collection with a property selector 
int hash = myList.GetSequenceHash(x => x.Id);

// Order-insensitive hash 
int hash = myList.GetSequenceHashOrdered();

// Direction-insensitive hash 
int hash = myList.GetSequenceHashDirected();
```

### Static Hash Generation

```csharp
using HashExtensions;

// Numeric hash from strings 
ulong numHash = Extensions.GetStaticHashNumber("foo", "bar");

// Alphanumeric hash from strings 
string textHash = Extensions.GetStaticHashText("foo", "bar");

// Control hash length (1–12) 
ulong shortHash = "example".GetStaticHashNumber(length: 6); 
string shortTextHash = "example".GetStaticHashText(length: 8);
```


## API Reference

See [HashExtensions/Extensions.cs](HashExtensions/Extensions.cs) for full documentation and XML comments.

## Target Frameworks

- .NET Standard 2.1
- .NET 6
- .NET 7
- .NET 8

## License

See [LICENSE](LICENSE) for details.

## Contributing

Contributions, issues, and feature requests are welcome!