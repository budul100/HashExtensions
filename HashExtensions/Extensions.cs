using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace HashExtensions
{
    public static class Extensions
    {
        #region Public Fields

        // Defined by length of hash creator output and ByteLength
        public const int HashLengthMax = 12;

        public const int HashLengthMin = 1;

        #endregion Public Fields

        #region Private Fields

        // Defined by int32
        private const int ByteLength = 4;

        private const string Characters = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        private const string Digits = "0123456789";
        private const string Separator = "\n";

        // Pre-calculated powers of 10 for better performance
        private static readonly ulong[] PowersOf10 =
        {
            1UL, 10UL, 100UL, 1000UL, 10000UL, 100000UL,
            1000000UL, 10000000UL, 100000000UL, 1000000000UL,
            10000000000UL, 100000000000UL, 1000000000000UL
        };

        #endregion Private Fields

        #region Public Methods

        /// <summary>
        /// Gets a sequence hash for the provided items.
        /// </summary>
        public static int GetSequenceHash(params object[] items)
        {
            return items?.GetSequenceHash() ?? 0;
        }

        /// <summary>
        /// Gets a sequence hash for the provided property selectors.
        /// </summary>
        public static int GetSequenceHash<T>(params Func<T, object>[] properties)
        {
            return properties?.GetSequenceHash() ?? 0;
        }

        /// <summary>
        /// Gets a sequence hash for the items in the collection.
        /// </summary>
        public static int GetSequenceHash<T>(this IEnumerable<T> items)
        {
            var result = default(int);

            if (items?.Any() ?? false)
            {
                var hash = new HashCode();

                foreach (var item in items)
                {
                    hash.Add(item);
                }

                hash.Add(items.Count());
                result = hash.ToHashCode();
            }

            return result;
        }

        /// <summary>
        /// Gets a sequence hash based on a specific property of each item.
        /// </summary>
        public static int GetSequenceHash<T, TProperty>(this IEnumerable<T> items, Func<T, TProperty> property)
        {
            var chain = items?
                .Select(property)?.ToArray();

            var result = chain.GetSequenceHash();
            return result;
        }

        /// <summary>
        /// Gets a sequence hash based on multiple properties of each item.
        /// </summary>
        public static int GetSequenceHash<T>(this IEnumerable<T> items, params Func<T, object>[] properties)
        {
            var result = items
                .GetSequenceHashes(properties)
                .GetSequenceHash();

            return result;
        }

        /// <summary>
        /// Gets a directional sequence hash (minimum of forward and reverse hash).
        /// </summary>
        public static int GetSequenceHashDirected<T>(params T[] items)
        {
            var result = items?.GetSequenceHashDirected() ?? 0;
            return result;
        }

        /// <summary>
        /// Gets a directional sequence hash (minimum of forward and reverse hash).
        /// </summary>
        public static int GetSequenceHashDirected<T>(this IEnumerable<T> items)
        {
            var hash = items.GetSequenceHash();
            var reverseHash = items?
                .Reverse()
                .GetSequenceHash() ?? 0;

            var result = hash < reverseHash ? hash : reverseHash;
            return result;
        }

        /// <summary>
        /// Gets a directional sequence hash based on a specific property.
        /// </summary>
        public static int GetSequenceHashDirected<T, TProperty>(this IEnumerable<T> items, Func<T, TProperty> property)
        {
            var chain = items?
                .Select(property)?.ToArray();

            var result = chain.GetSequenceHashDirected();
            return result;
        }

        /// <summary>
        /// Gets an ordered sequence hash (items are sorted before hashing).
        /// </summary>
        public static int GetSequenceHashOrdered<T>(params T[] items)
        {
            var result = items?.GetSequenceHashOrdered() ?? 0;
            return result;
        }

        /// <summary>
        /// Gets an ordered sequence hash (items are sorted before hashing).
        /// </summary>
        public static int GetSequenceHashOrdered<T>(this IEnumerable<T> items)
        {
            var result = items?
                .OrderBy(s => s)?
                .GetSequenceHash() ?? 0;

            return result;
        }

        /// <summary>
        /// Gets an ordered sequence hash based on a specific property.
        /// </summary>
        public static int GetSequenceHashOrdered<T, TProperty>(this IEnumerable<T> items, Func<T, TProperty> property)
        {
            var chain = items?
                .Select(property)?.ToArray();

            var result = chain.GetSequenceHashOrdered();
            return result;
        }

        /// <summary>
        /// Gets a static hash number from multiple string values.
        /// </summary>
        public static ulong GetStaticHashNumber(params string[] values)
        {
            return values.GetStaticHashNumber();
        }

        /// <summary>
        /// Gets a static hash number from a collection of string values.
        /// </summary>
        public static ulong GetStaticHashNumber(this IEnumerable<string> values, int length = HashLengthMax)
        {
            if (!(values?.Any() ?? false))
                return 0;

            if (values.All(v => string.IsNullOrEmpty(v)))
                return 0;

            var merged = string.Join(
                separator: Separator,
                values: values);

            return merged.GetStaticHashNumber(length);
        }

        /// <summary>
        /// Gets a static hash number from a string value.
        /// </summary>
        /// <param name="value">The input string to hash</param>
        /// <param name="length">The desired length of the output hash (1-12)</param>
        /// <returns>A numeric hash of the specified length, or 0 if input is null/empty</returns>
        public static ulong GetStaticHashNumber(this string value, int length = HashLengthMax)
        {
            if (string.IsNullOrEmpty(value))
                return 0;

            ValidateHashLength(length, nameof(length));

            var hashString = value.GetHashString(size: length, availableChars: Digits);

            if (string.IsNullOrEmpty(hashString))
                return 0;

            var result = ulong.Parse(s: hashString, provider: CultureInfo.InvariantCulture);
            return result.Limit(length);
        }

        /// <summary>
        /// Gets a static hash text from multiple string values.
        /// </summary>
        public static string GetStaticHashText(params string[] values)
        {
            return values.GetStaticHashText();
        }

        /// <summary>
        /// Gets a static hash text from a collection of string values.
        /// </summary>
        public static string GetStaticHashText(this IEnumerable<string> values, int length = HashLengthMax)
        {
            if (!(values?.Any() ?? false))
                return string.Empty;

            var allValues = string.Join(separator: Separator, values: values);
            return allValues.GetStaticHashText(length);
        }

        /// <summary>
        /// Gets a static hash text from a string value.
        /// </summary>
        /// <param name="value">The input string to hash</param>
        /// <param name="length">The desired length of the output hash (1-12)</param>
        /// <returns>A hash string using alphanumeric characters, or empty string if input is null/empty</returns>
        public static string GetStaticHashText(this string value, int length = HashLengthMax)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;

            ValidateHashLength(length, nameof(length));

            return value.GetHashString(size: length, availableChars: Characters);
        }

        #endregion Public Methods

        #region Private Methods

        /// <summary>
        /// Generates a hash string of specified length using the provided character set.
        /// </summary>
        private static string GetHashString(this string value, int size, string availableChars)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;

            // Use .NET 6+ simplified API if available, fallback to classic approach
            byte[] hash;

#if NET6_0_OR_GREATER
            var bytes = Encoding.UTF8.GetBytes(value);
            hash = SHA256.HashData(bytes);
#else
            using (var sha256 = SHA256.Create())
            {
                var bytes = Encoding.UTF8.GetBytes(value);
                hash = sha256.ComputeHash(bytes);
            }
#endif

            var hashString = new StringBuilder(size);
            var position = 0;
            var index = 0;
            var length = hash.Length - ByteLength;

            while (index <= length && position < size)
            {
                var hashNumber = Math.Abs(BitConverter.ToInt32(hash, index));
                var currentChar = availableChars[hashNumber % availableChars.Length];

                hashString.Append(currentChar);

                // Fixed: Prevent division by zero
                var remaining = size - position;
                index += remaining > 1 ? Math.Max(1, (length - index) / remaining) : length - index;
                position++;
            }

            return hashString.ToString();
        }

        /// <summary>
        /// Gets sequence hashes for multiple property selectors.
        /// </summary>
        private static IEnumerable<int> GetSequenceHashes<T, TProperty>(this IEnumerable<T> items, Func<T, TProperty>[] properties)
        {
            foreach (var property in properties)
            {
                yield return items.GetSequenceHash(property);
            }
        }

        /// <summary>
        /// Limits a ulong value to have exactly the specified number of digits.
        /// </summary>
        private static ulong Limit(this ulong value, int length)
        {
            if (length <= 0 || length >= PowersOf10.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(length),
                    $"Length must be between 1 and {PowersOf10.Length - 1}");
            }

            var min = PowersOf10[length - 1];
            var max = PowersOf10[length] - min;

            return (value % max) + min;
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
}