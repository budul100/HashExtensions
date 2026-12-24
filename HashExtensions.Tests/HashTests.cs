using System;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using Xunit;

namespace HashExtensions.Tests;

public class HashTests
{
    #region Private Fields

    private const int RandomTextLength = 1000000;

    private static readonly string[] characterArray = ["a", "b"];

    private static readonly int[] intArray = [1, 2, 3];

    private static readonly string[] lines = ["a\nb"];

    // Created once for all tests (xUnit creates a new class instance per test)
    private static readonly Lazy<string> randomTextSource = new(() => RandomString(RandomTextLength));

    private static readonly string[] textArray = ["Hello", "World", "Test"];
    private static readonly string[] values = ["Hello", "World", "Test"];

    #endregion Private Fields

    #region Private Properties

    private static string RandomText => randomTextSource.Value;

    #endregion Private Properties

    #region Public Methods

    [Fact]
    public void GetSequenceHashDirected_AnySource_ShouldEnumerateOnlyOnce()
    {
        // Arrange
        var calls = 0;
        var source = Enumerable.Range(1, 3).Select(i =>
        {
            calls++;
            return i;
        });

        // Act
        _ = source.GetSequenceHashDirected();

        // Assert
        Assert.Equal(3, calls);
    }

    [Fact]
    public void GetSequenceHashDirected_ReversedSequences_ShouldBeEqual()
    {
        // Arrange & Act
        var hash1 = Extensions.GetSequenceHashDirected("a", "b", "c");
        var hash2 = Extensions.GetSequenceHashDirected("c", "b", "a");
        var hash3 = Extensions.GetSequenceHashDirected("a", "c", "b");

        // Assert
        Assert.Equal(hash1, hash2);
        Assert.NotEqual(hash1, hash3);
    }

    [Fact]
    public void GetSequenceHashOrdered_AnySource_ShouldEnumerateOnlyOnce()
    {
        // Arrange
        var calls = 0;
        var source = Enumerable.Range(1, 3).Select(i =>
        {
            calls++;
            return i;
        });

        // Act
        _ = source.GetSequenceHashOrdered();

        // Assert
        Assert.Equal(3, calls);
    }

    [Fact]
    public void GetSequenceHashOrdered_DifferentOrders_ShouldBeEqual()
    {
        // Arrange & Act
        var hash1 = Extensions.GetSequenceHashOrdered("a", "b", "c");
        var hash2 = Extensions.GetSequenceHashOrdered("c", "b", "a");
        var hash3 = Extensions.GetSequenceHashOrdered("a", "c", "b");

        // Assert
        Assert.Equal(hash1, hash2);
        Assert.Equal(hash1, hash3);
    }

    [Fact]
    public void GetSequenceHashOrdered_NotComparableItems_ShouldNotThrow()
    {
        // Arrange & Act (int, string and double are not comparable to each other)
        var hash1 = Extensions.GetSequenceHashOrdered<object>(1, "a", 2.5);
        var hash2 = Extensions.GetSequenceHashOrdered<object>(2.5, "a", 1);

        // Assert
        Assert.Equal(hash1, hash2);
    }

    [Fact]
    public void GetSequenceHash_AnySource_ShouldEnumerateOnlyOnce()
    {
        // Arrange
        var calls = 0;
        var source = Enumerable.Range(1, 3).Select(i =>
        {
            calls++;
            return i;
        });

        // Act
        _ = source.GetSequenceHash();

        // Assert
        Assert.Equal(3, calls);
    }

    [Fact]
    public void GetSequenceHash_DifferentSequences_ShouldProduceDifferentHashes()
    {
        // Arrange & Act
        var hash1 = Extensions.GetSequenceHash(-1841707084, 881919246, 1060284364);
        var hash2 = Extensions.GetSequenceHash(-1375185562, 1060284364);

        // Assert
        Assert.NotEqual(hash1, hash2);
    }

    [Fact]
    public void GetSequenceHash_EmptySequence_ShouldReturnZero()
    {
        // Arrange
        var emptyArray = Array.Empty<string>();

        // Act
        var result = emptyArray.GetSequenceHash();

        // Assert
        Assert.Equal(0, result);
    }

    [Fact]
    public void GetSequenceHash_MixedTypes_ShouldBeSupported()
    {
        // Arrange & Act
        var hash1 = Extensions.GetSequenceHash(1, "a", 2.5);
        var hash2 = Extensions.GetSequenceHash(1, "a", 2.5);

        // Assert
        Assert.Equal(hash1, hash2);
        Assert.NotEqual(0, hash1);
    }

    [Fact]
    public void GetSequenceHash_MultipleProperties_ShouldEnumerateSourceOnlyOnce()
    {
        // Arrange
        var calls = 0;
        var source = Enumerable.Range(1, 3).Select(i =>
        {
            calls++;
            return (Id: i, Name: i.ToString(provider: CultureInfo.InvariantCulture));
        });

        // Act
        var hash1 = source.GetSequenceHash(x => x.Id, x => x.Name);
        var hash2 = source.GetSequenceHash(x => x.Id, x => x.Name);

        // Assert
        Assert.Equal(hash1, hash2);
        Assert.Equal(6, calls);
    }

    [Fact]
    public void GetSequenceHash_NullSequence_ShouldReturnZero()
    {
        // Arrange
        string[]? nullArray = null;

        // Act
        var result = nullArray.GetSequenceHash();

        // Assert
        Assert.Equal(0, result);
    }

    [Fact]
    public void GetSequenceHash_PropertySelector_ShouldEqualHashOfSelectedValues()
    {
        // Arrange
        var items = new[] { (Id: 1, Name: "a"), (Id: 2, Name: "b"), (Id: 3, Name: "c") };

        // Act
        var result1 = items.GetSequenceHash(x => x.Id);
        var result2 = intArray.GetSequenceHash();

        // Assert
        Assert.Equal(result1, result2);
    }

    [Fact]
    public void GetSequenceHash_SameSequences_ShouldProduceSameHashes()
    {
        // Arrange & Act
        var hash1 = Extensions.GetSequenceHash("a", "b", "c");
        var hash2 = Extensions.GetSequenceHash("a", "b", "c");

        // Assert
        Assert.Equal(hash1, hash2);
    }

    [Fact]
    public void GetSequenceHash_ValueTypeArray_ShouldHashContentAndNotReference()
    {
        // Arrange & Act
        var hash1 = Extensions.GetSequenceHash([1, 2, 3]);
        var hash2 = Extensions.GetSequenceHash(1, 2, 3);

        // Assert
        Assert.Equal(hash1, hash2);
    }

    [Fact]
    public void GetStaticHashNumber_DifferentInputs_ShouldProduceDifferentResults()
    {
        // Arrange & Act
        var result1 = "ASTPAR".GetStaticHashNumber(8);
        var result2 = "ASTPAS".GetStaticHashNumber(8);

        // Assert
        Assert.NotEqual(result1, result2);
    }

    [Fact]
    public void GetStaticHashNumber_DifferentLengths_ShouldProduceDifferentResults()
    {
        // Arrange & Act
        var result1 = RandomText.GetStaticHashNumber(4);
        var result2 = RandomText.GetStaticHashNumber();

        // Assert
        Assert.NotEqual(result1, result2);
    }

    [Theory]
    [InlineData(4, 1000, 9999)]
    [InlineData(6, 100000, 999999)]
    public void GetStaticHashNumber_DigitLimits_ShouldBeRespected(int length, ulong minExpected, ulong maxExpected)
    {
        // Arrange
        const string input = "TestString";

        // Act
        var result = input.GetStaticHashNumber(length);

        // Assert
        Assert.InRange(result, minExpected, maxExpected);
    }

    [Fact]
    public void GetStaticHashNumber_EmptyArray_ShouldHandleGracefully()
    {
        // Arrange
        var emptyArray = new string?[] { string.Empty, null };

        // Act
        var result = emptyArray.GetStaticHashNumber();

        // Assert
        Assert.Equal(0UL, result);
    }

    [Fact]
    public void GetStaticHashNumber_EmptyCollection_ShouldReturnZero()
    {
        // Arrange
        var emptyCollection = Array.Empty<string>();

        // Act
        var result = emptyCollection.GetStaticHashNumber();

        // Assert
        Assert.Equal(0UL, result);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(13)]
    public void GetStaticHashNumber_InvalidLengthWithEmptyInput_ShouldThrowArgumentOutOfRangeException(int invalidLength)
    {
        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => string.Empty.GetStaticHashNumber(invalidLength));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(13)]
    public void GetStaticHashNumber_InvalidLength_ShouldThrowArgumentOutOfRangeException(int invalidLength)
    {
        // Arrange
        const string input = "test";

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => input.GetStaticHashNumber(invalidLength));
    }

    [Fact]
    public void GetStaticHashNumber_KnownValues_ShouldStayStable()
    {
        // Arrange
        var longText = new string('x', 5000);

        // Act & Assert
        Assert.Equal(925197UL, "TestString".GetStaticHashNumber(6));
        Assert.Equal(890330425197UL, "TestString".GetStaticHashNumber(12));
        Assert.Equal(26797893UL, longText.GetStaticHashNumber(8));
        Assert.Equal(85129210UL, textArray.GetStaticHashNumber(8));
    }

    [Fact]
    public void GetStaticHashNumber_LeadingDigit_ShouldBeRoughlyUniform()
    {
        // Arrange
        const int count = 20000;
        var firstDigits = Enumerable.Range(0, count)
            .Select(i => i
                .ToString(provider: CultureInfo.InvariantCulture)
                .GetStaticHashNumber(6)
                .ToString(provider: CultureInfo.InvariantCulture)[0])
            .GroupBy(c => c)
            .ToDictionary(g => g.Key, g => g.Count());

        // Act & Assert (uniform would be 11.1 % per digit 1 to 9)
        Assert.Equal(9, firstDigits.Count);

        foreach (var share in firstDigits.Values.Select(v => (double)v / count))
        {
            Assert.InRange(share, 0.09, 0.13);
        }
    }

    [Fact]
    public void GetStaticHashNumber_MultipleValues_ShouldCombineCorrectly()
    {
        // Arrange
        var values = new[] { "Hello", "World", "Test" };

        // Act
        var result1 = Extensions.GetStaticHashNumber(values);
        var result2 = values.GetStaticHashNumber();

        // Assert
        Assert.Equal(result1, result2);
        Assert.NotEqual(0UL, result1);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void GetStaticHashNumber_NullOrEmpty_ShouldReturnZero(string? input)
    {
        // Act
        var result = input.GetStaticHashNumber();

        // Assert
        Assert.Equal(0UL, result);
    }

    [Fact]
    public void GetStaticHashNumber_SameInputs_ShouldProduceSameResults()
    {
        // Arrange
        const string input = "TestString";

        // Act
        var result1 = input.GetStaticHashNumber(6);
        var result2 = input.GetStaticHashNumber(6);

        // Assert
        Assert.Equal(result1, result2);
    }

    [Theory]
    [InlineData("ASTPAR", 8)]
    [InlineData("TestString", 6)]
    public void GetStaticHashNumber_ValidInput_ShouldNotReturnZero(string input, int length)
    {
        // Act
        var result = input.GetStaticHashNumber(length);

        // Assert
        Assert.NotEqual(0UL, result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("a")]
    [InlineData("Hello World")]
    [InlineData("Very long string with lots of characters to test the hash function")]
    public void GetStaticHashText_ConsistentResults_ForVariousInputs(string input)
    {
        // Act
        var result1 = input.GetStaticHashText(6);
        var result2 = input.GetStaticHashText(6);

        // Assert
        if (string.IsNullOrEmpty(input))
        {
            Assert.Equal(string.Empty, result1);
            Assert.Equal(string.Empty, result2);
        }
        else
        {
            Assert.Equal(result1, result2);
            Assert.Equal(6, result1.Length);
        }
    }

    [Fact]
    public void GetStaticHashText_DifferentInputs_ShouldProduceDifferentResults()
    {
        // Arrange & Act
        var result1 = RandomText.GetStaticHashText();
        var result2 = (RandomText + "x").GetStaticHashText();

        // Assert
        Assert.NotEqual(result1, result2);
    }

    [Fact]
    public void GetStaticHashText_DifferentValueSplits_ShouldProduceDifferentResults()
    {
        // Arrange & Act
        var result1 = lines.GetStaticHashText();
        var result2 = characterArray.GetStaticHashText();

        // Assert
        Assert.NotEqual(result1, result2);
    }

    [Fact]
    public void GetStaticHashText_EmptyCollection_ShouldReturnEmpty()
    {
        // Arrange
        var emptyCollection = Array.Empty<string>();

        // Act
        var result = emptyCollection.GetStaticHashText();

        // Assert
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void GetStaticHashText_EmptyValues_ShouldReturnEmpty()
    {
        // Arrange
        var values = new string?[] { string.Empty, null };

        // Act
        var result = values.GetStaticHashText();

        // Assert
        Assert.Equal(string.Empty, result);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(13)]
    public void GetStaticHashText_InvalidLength_ShouldThrowArgumentOutOfRangeException(int invalidLength)
    {
        // Arrange
        const string input = "test";

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => input.GetStaticHashText(invalidLength));
    }

    [Fact]
    public void GetStaticHashText_KnownValues_ShouldStayStable()
    {
        // Arrange
        var longText = new string('x', 5000);

        // Surrogate pair exactly on the 1024 byte chunk boundary
        var boundaryText = new string('a', 1023) + "\U0001F384" + new string('b', 10);

        // Act & Assert
        Assert.Equal("XRWFRTB4", "TestString".GetStaticHashText(8));
        Assert.Equal("XRWFRTB4JAVD", "TestString".GetStaticHashText());
        Assert.Equal("E", "a".GetStaticHashText(1));
        Assert.Equal("X48TCMDP8PCC", longText.GetStaticHashText());
        Assert.Equal("LJXPN5Z68RJE", boundaryText.GetStaticHashText());
        Assert.Equal("QZAVPPMXWNY8", values.GetStaticHashText());
    }

    [Fact]
    public void GetStaticHashText_LargeInput_ShouldCompleteInReasonableTime()
    {
        // Arrange
        var largeInput = RandomString(1000000);

        // Act
        var stopwatch = Stopwatch.StartNew();
        var result = largeInput.GetStaticHashText();
        stopwatch.Stop();

        // Assert
        Assert.NotEqual(string.Empty, result);
        Assert.True(stopwatch.Elapsed.TotalSeconds < 5, $"Hash generation took too long: {stopwatch.Elapsed.TotalSeconds} seconds");
    }

    [Fact]
    public void GetStaticHashText_MultipleValues_ShouldCombineCorrectly()
    {
        // Arrange
        var values = new[] { "Hello", "World", "Test" };

        // Act
        var result1 = Extensions.GetStaticHashText(values);
        var result2 = values.GetStaticHashText();

        // Assert
        Assert.Equal(result1, result2);
        Assert.NotEqual(string.Empty, result1);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void GetStaticHashText_NullOrEmpty_ShouldReturnEmpty(string? input)
    {
        // Act
        var result = input.GetStaticHashText();

        // Assert
        Assert.Equal(string.Empty, result);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(8)]
    [InlineData(12)]
    public void GetStaticHashText_RequestedLength_ShouldReturnCorrectLength(int length)
    {
        // Arrange & Act
        var result1 = RandomText.GetStaticHashText(length);
        var result2 = "1234567890".GetStaticHashText(length);
        var result3 = "1".GetStaticHashText(length);

        // Assert
        Assert.Equal(length, result1.Length);
        Assert.Equal(length, result2.Length);
        Assert.Equal(length, result3.Length);
    }

    [Fact]
    public void GetStaticHashText_SameInputs_ShouldProduceSameResults()
    {
        // Arrange
        const string input = "TestString";

        // Act
        var result1 = input.GetStaticHashText(8);
        var result2 = input.GetStaticHashText(8);

        // Assert
        Assert.Equal(result1, result2);
    }

    [Fact]
    public void GetStaticHashText_SpecialCharacters_ShouldHandleCorrectly()
    {
        // Arrange
        const string specialChars = "äöüß🎄🎅🎁\r\n\t\"'\\";

        // Act
        var result = specialChars.GetStaticHashText(8);

        // Assert
        Assert.Equal(8, result.Length);
        Assert.NotEqual(string.Empty, result);
    }

    [Fact]
    public void GetStaticHashText_WithMaxLength_ShouldReturnCorrectLength()
    {
        // Arrange
        const int length = Extensions.HashLengthMax;

        // Act
        var result1 = RandomText.GetStaticHashText(length);
        var result2 = "1234567890".GetStaticHashText(length);
        var result3 = "1".GetStaticHashText(length);

        // Assert
        Assert.Equal(length, result1.Length);
        Assert.Equal(length, result2.Length);
        Assert.Equal(length, result3.Length);
    }

    [Fact]
    public void GetStaticHashText_WithMinLength_ShouldReturnCorrectLength()
    {
        // Arrange
        const int length = Extensions.HashLengthMin;

        // Act
        var result1 = RandomText.GetStaticHashText(length);
        var result2 = "1234567890".GetStaticHashText(length);
        var result3 = "1".GetStaticHashText(length);

        // Assert
        Assert.Equal(length, result1.Length);
        Assert.Equal(length, result2.Length);
        Assert.Equal(length, result3.Length);
    }

    #endregion Public Methods

    #region Private Methods

    private static string RandomString(int length)
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

        // New instance with fixed seed, so the result is reproducible and independent of the test order
        var random = new Random(42);

        return new string(random.GetItems<char>(chars, length));
    }

    #endregion Private Methods
}
