using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace HashExtensions;

/// <summary>
/// Provides extension methods for sequence hashing and deterministic static hashes for strings.
/// </summary>
public static class Extensions
{
    #region Public Fields

    /// <summary>
    /// The maximum supported length of static hashes (limited by the digits of <see cref="ulong"/>).
    /// </summary>
    public const int HashLengthMax = 12;

    /// <summary>
    /// The minimum supported length of static hashes.
    /// </summary>
    public const int HashLengthMin = 1;

    #endregion Public Fields

    #region Private Fields

    // Size of the stack buffer used for UTF-8 encoding
    private const int BufferSize = 1024;

    // Each character of a text hash consumes one UInt16 of the SHA-256 output
    private const int CharacterBytes = sizeof(ushort);

    private const string Characters = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";

    #endregion Private Fields

    #region Private Properties

    // Pre-calculated powers of 10 (stored in the data section, no allocation)
    private static ReadOnlySpan<ulong> PowersOf10 =>
    [
        1UL, 10UL, 100UL, 1000UL, 10000UL, 100000UL,
        1000000UL, 10000000UL, 100000000UL, 1000000000UL,
        10000000000UL, 100000000000UL, 1000000000000UL
    ];

    #endregion Private Properties

    #region Public Methods

    /// <summary>
    /// Gets a sequence hash for the provided items of mixed types.
    /// Note: Sequence hashes are based on <see cref="HashCode"/> and are therefore
    /// NOT stable across processes. Do not persist them.
    /// </summary>
    public static int GetSequenceHash(params object?[]? items)
    {
        return items.GetSequenceHash();
    }

    /// <summary>
    /// Gets a sequence hash for the provided items.
    /// Note: Sequence hashes are based on <see cref="HashCode"/> and are therefore
    /// NOT stable across processes. Do not persist them.
    /// </summary>
    public static int GetSequenceHash<T>(params T[]? items)
    {
        return items.GetSequenceHash();
    }

    /// <summary>
    /// Gets a sequence hash for the items in the collection (single enumeration).
    /// Null and empty collections result in 0.
    /// </summary>
    public static int GetSequenceHash<T>(this IEnumerable<T>? items)
    {
        if (items is null)
        {
            return 0;
        }

        if (items is T[] array)
        {
            return ComputeSequenceHash<T>(array, reverse: false);
        }

        if (items is List<T> list)
        {
            return ComputeSequenceHash<T>(CollectionsMarshal.AsSpan(list), reverse: false);
        }

        var hash = new HashCode();
        var count = 0;

        foreach (var item in items)
        {
            hash.Add(item);
            count++;
        }

        return Complete(ref hash, count);
    }

    /// <summary>
    /// Gets a sequence hash based on a specific property of each item.
    /// </summary>
    public static int GetSequenceHash<T, TProperty>(this IEnumerable<T>? items, Func<T, TProperty> property)
    {
        ArgumentNullException.ThrowIfNull(property);

        if (items is null)
        {
            return 0;
        }

        var hash = new HashCode();
        var count = 0;

        foreach (var item in items)
        {
            hash.Add(property(item));
            count++;
        }

        return Complete(ref hash, count);
    }

    /// <summary>
    /// Gets a sequence hash based on multiple properties of each item.
    /// </summary>
    public static int GetSequenceHash<T>(this IEnumerable<T>? items, params Func<T, object?>[] properties)
    {
        if (items is null)
        {
            return 0;
        }

        ArgumentNullException.ThrowIfNull(properties);

        // Materialize once, because every property selector enumerates the items
        var source = items as T[] ?? items.ToArray();
        var hashes = new int[properties.Length];

        for (var index = 0; index < properties.Length; index++)
        {
            hashes[index] = source.GetSequenceHash(properties[index]);
        }

        return hashes.GetSequenceHash();
    }

    /// <summary>
    /// Gets a directional sequence hash (minimum of forward and reverse hash).
    /// </summary>
    public static int GetSequenceHashDirected<T>(params T[]? items)
    {
        return items.GetSequenceHashDirected();
    }

    /// <summary>
    /// Gets a directional sequence hash (minimum of forward and reverse hash).
    /// </summary>
    public static int GetSequenceHashDirected<T>(this IEnumerable<T>? items)
    {
        if (items is null)
        {
            return 0;
        }

        var array = items as T[] ?? items.ToArray();

        var forward = ComputeSequenceHash<T>(array, reverse: false);
        var backward = ComputeSequenceHash<T>(array, reverse: true);

        return Math.Min(forward, backward);
    }

    /// <summary>
    /// Gets a directional sequence hash based on a specific property.
    /// </summary>
    public static int GetSequenceHashDirected<T, TProperty>(this IEnumerable<T>? items, Func<T, TProperty> property)
    {
        ArgumentNullException.ThrowIfNull(property);

        return items is null
            ? 0
            : items.Select(property).GetSequenceHashDirected();
    }

    /// <summary>
    /// Gets an ordered sequence hash (the result does not depend on the order of the items).
    /// </summary>
    public static int GetSequenceHashOrdered<T>(params T[]? items)
    {
        return items.GetSequenceHashOrdered();
    }

    /// <summary>
    /// Gets an ordered sequence hash (the result does not depend on the order of the items).
    /// The hash codes of the items are sorted, so the items do not need to be comparable.
    /// </summary>
    public static int GetSequenceHashOrdered<T>(this IEnumerable<T>? items)
    {
        if (items is null)
        {
            return 0;
        }

        var codes = items
            .Select(item => EqualityComparer<T>.Default.GetHashCode(item!))
            .ToArray();

        Array.Sort(codes);

        return ComputeSequenceHash<int>(codes, reverse: false);
    }

    /// <summary>
    /// Gets an ordered sequence hash based on a specific property.
    /// </summary>
    public static int GetSequenceHashOrdered<T, TProperty>(this IEnumerable<T>? items, Func<T, TProperty> property)
    {
        ArgumentNullException.ThrowIfNull(property);

        return items is null
            ? 0
            : items.Select(property).GetSequenceHashOrdered();
    }

    /// <summary>
    /// Gets a static hash number from multiple string values.
    /// </summary>
    public static ulong GetStaticHashNumber(params string?[]? values)
    {
        return values.GetStaticHashNumber();
    }

    /// <summary>
    /// Gets a static hash number from a collection of string values.
    /// </summary>
    /// <param name="values">The input strings to hash (null entries are treated as empty)</param>
    /// <param name="length">The desired length of the output hash (1-12)</param>
    /// <returns>A numeric hash of the specified length, or 0 if all inputs are null/empty</returns>
    public static ulong GetStaticHashNumber(this IEnumerable<string?>? values, int length = HashLengthMax)
    {
        ValidateHashLength(length, nameof(length));

        Span<byte> hash = stackalloc byte[SHA256.HashSizeInBytes];

        return TryComputeHash(values, hash)
            ? ToNumber(hash, length)
            : 0;
    }

    /// <summary>
    /// Gets a static hash number from a string value.
    /// </summary>
    /// <param name="value">The input string to hash</param>
    /// <param name="length">The desired length of the output hash (1-12)</param>
    /// <returns>A numeric hash of the specified length, or 0 if input is null/empty</returns>
    public static ulong GetStaticHashNumber(this string? value, int length = HashLengthMax)
    {
        ValidateHashLength(length, nameof(length));

        if (string.IsNullOrEmpty(value))
        {
            return 0;
        }

        Span<byte> hash = stackalloc byte[SHA256.HashSizeInBytes];
        ComputeHash(value, hash);

        return ToNumber(hash, length);
    }

    /// <summary>
    /// Gets a static hash text from multiple string values.
    /// </summary>
    public static string GetStaticHashText(params string?[]? values)
    {
        return values.GetStaticHashText();
    }

    /// <summary>
    /// Gets a static hash text from a collection of string values.
    /// </summary>
    /// <param name="values">The input strings to hash (null entries are treated as empty)</param>
    /// <param name="length">The desired length of the output hash (1-12)</param>
    /// <returns>A hash string using alphanumeric characters, or empty string if all inputs are null/empty</returns>
    public static string GetStaticHashText(this IEnumerable<string?>? values, int length = HashLengthMax)
    {
        ValidateHashLength(length, nameof(length));

        Span<byte> hash = stackalloc byte[SHA256.HashSizeInBytes];

        return TryComputeHash(values, hash)
            ? ToText(hash, length)
            : string.Empty;
    }

    /// <summary>
    /// Gets a static hash text from a string value.
    /// </summary>
    /// <param name="value">The input string to hash</param>
    /// <param name="length">The desired length of the output hash (1-12)</param>
    /// <returns>A hash string using alphanumeric characters, or empty string if input is null/empty</returns>
    public static string GetStaticHashText(this string? value, int length = HashLengthMax)
    {
        ValidateHashLength(length, nameof(length));

        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        Span<byte> hash = stackalloc byte[SHA256.HashSizeInBytes];
        ComputeHash(value, hash);

        return ToText(hash, length);
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Feeds the UTF-8 bytes of a string into the hasher, using a fixed size stack buffer.
    /// </summary>
    private static void AppendUtf8(IncrementalHash hasher, string value)
    {
        Span<byte> buffer = stackalloc byte[BufferSize];

        var encoder = Encoding.UTF8.GetEncoder();
        var remaining = value.AsSpan();
        bool completed;

        do
        {
            encoder.Convert(
                chars: remaining,
                bytes: buffer,
                flush: true,
                charsUsed: out var charsUsed,
                bytesUsed: out var bytesUsed,
                completed: out completed);

            hasher.AppendData(buffer[..bytesUsed]);
            remaining = remaining[charsUsed..];
        }
        while (!completed);
    }

    /// <summary>
    /// Finishes a sequence hash which was filled item by item.
    /// </summary>
    private static int Complete(ref HashCode hash, int count)
    {
        if (count == 0)
        {
            return 0;
        }

        hash.Add(count);

        return hash.ToHashCode();
    }

    /// <summary>
    /// Computes the SHA-256 hash of the UTF-8 representation of a string.
    /// </summary>
    private static void ComputeHash(string value, Span<byte> destination)
    {
        var byteCount = Encoding.UTF8.GetByteCount(value);

        if (byteCount <= BufferSize)
        {
            // Short strings: one-shot hashing without any allocation
            Span<byte> buffer = stackalloc byte[BufferSize];
            var written = Encoding.UTF8.GetBytes(value, buffer);

            SHA256.HashData(buffer[..written], destination);
        }
        else
        {
            // Long strings: hash in chunks, so no large byte array is needed
            using var hasher = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);

            AppendUtf8(hasher, value);
            hasher.GetHashAndReset(destination);
        }
    }

    /// <summary>
    /// Computes the number of items and the hash for a span, optionally in reverse order.
    /// </summary>
    private static int ComputeSequenceHash<T>(ReadOnlySpan<T> items, bool reverse)
    {
        if (items.IsEmpty)
        {
            return 0;
        }

        var hash = new HashCode();

        if (reverse)
        {
            for (var index = items.Length - 1; index >= 0; index--)
            {
                hash.Add(items[index]);
            }
        }
        else
        {
            foreach (var item in items)
            {
                hash.Add(item);
            }
        }

        hash.Add(items.Length);

        return hash.ToHashCode();
    }

    /// <summary>
    /// Converts the hash into a number with exactly the specified number of digits.
    /// </summary>
    private static ulong ToNumber(ReadOnlySpan<byte> hash, int length)
    {
        var min = PowersOf10[length - 1];
        var range = PowersOf10[length] - min;

        return BinaryPrimitives.ReadUInt64LittleEndian(hash) % range + min;
    }

    /// <summary>
    /// Converts the hash into a text of the specified length using the alphanumeric character set.
    /// </summary>
    private static string ToText(ReadOnlySpan<byte> hash, int length)
    {
        Span<char> chars = stackalloc char[length];

        for (var index = 0; index < length; index++)
        {
            var number = BinaryPrimitives.ReadUInt16LittleEndian(hash[(index * CharacterBytes)..]);
            chars[index] = Characters[number % Characters.Length];
        }

        return new string(chars);
    }

    /// <summary>
    /// Computes the SHA-256 hash of a collection of strings. Each value is prefixed
    /// by its UTF-8 byte length, so different splits of the same text never collide.
    /// </summary>
    /// <returns>False, if the collection is null or contains only null/empty values</returns>
    private static bool TryComputeHash(IEnumerable<string?>? values, Span<byte> destination)
    {
        if (values is null)
        {
            return false;
        }

        using var hasher = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);

        Span<byte> prefix = stackalloc byte[sizeof(int)];
        var hasContent = false;

        foreach (var value in values)
        {
            var text = value ?? string.Empty;

            hasContent |= text.Length > 0;

            BinaryPrimitives.WriteInt32LittleEndian(
                destination: prefix,
                value: Encoding.UTF8.GetByteCount(text));

            hasher.AppendData(prefix);

            if (text.Length > 0)
            {
                AppendUtf8(hasher, text);
            }
        }

        if (!hasContent)
        {
            return false;
        }

        hasher.GetHashAndReset(destination);

        return true;
    }

    /// <summary>
    /// Validates that the hash length is within acceptable bounds.
    /// </summary>
    private static void ValidateHashLength(int length, string paramName)
    {
        if (length < HashLengthMin)
        {
            throw new ArgumentOutOfRangeException(paramName,
                $"Hash length must be at least {HashLengthMin}");
        }

        if (length > HashLengthMax)
        {
            throw new ArgumentOutOfRangeException(paramName,
                $"Hash length cannot exceed {HashLengthMax}");
        }
    }

    #endregion Private Methods
}
