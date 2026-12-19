using FzLib.Collections;
using Xunit;

namespace FzLib.Tests.Collections;

public class EnumerableExtensionTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    private static async IAsyncEnumerable<T> AsAsyncEnumerable<T>(IEnumerable<T> items)
    {
        foreach (var item in items)
        {
            await Task.CompletedTask;
            yield return item;
        }
    }

    [Fact]
    public void Batch_WithRemainder_Should_ReturnFullAndLastPartialBatch()
    {
        var batches = Enumerable.Range(1, 5).Batch(2).ToList();
        Assert.Equal(3, batches.Count);
        Assert.Equal(new[] { 1, 2 }, batches[0]);
        Assert.Equal(new[] { 3, 4 }, batches[1]);
        Assert.Equal(new[] { 5 }, batches[2]);
    }

    [Fact]
    public void Batch_WithExactMultiple_Should_ReturnAllFullBatches()
    {
        var batches = Enumerable.Range(1, 6).Batch(3).ToList();
        Assert.Equal(2, batches.Count);
        Assert.Equal(new[] { 1, 2, 3 }, batches[0]);
        Assert.Equal(new[] { 4, 5, 6 }, batches[1]);
    }

    [Fact]
    public void Batch_WithBatchSizeOne_Should_ReturnSingleItemBatches()
    {
        var batches = new[] { "a", "b", "c" }.AsEnumerable().Batch(1).ToList();
        Assert.Equal(3, batches.Count);
        Assert.All(batches, batch => Assert.Single(batch));
    }

    [Fact]
    public void Batch_WithBatchSizeLargerThanSource_Should_ReturnSingleBatch()
    {
        var batches = new[] { 1, 2, 3 }.AsEnumerable().Batch(10).ToList();
        Assert.Single(batches);
        Assert.Equal(new[] { 1, 2, 3 }, batches[0]);
    }

    [Fact]
    public void Batch_WithEmptySource_Should_ReturnNoBatches()
    {
        Assert.Empty(Array.Empty<int>().AsEnumerable().Batch(3));
    }

    [Fact]
    public void Batch_Should_BeLazy()
    {
        bool enumerated = false;
        IEnumerable<int> Source()
        {
            enumerated = true;
            yield return 1;
            yield return 2;
        }

        var result = Source().Batch(2);
        Assert.False(enumerated);
        Assert.Single(result);
        Assert.True(enumerated);
    }

    [Fact]
    public void Batch_WithNonPositiveBatchSize_Should_ThrowArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Enumerable.Range(1, 3).Batch(0).ToList());
        Assert.Throws<ArgumentOutOfRangeException>(() => Enumerable.Range(1, 3).Batch(-1).ToList());
    }

    [Fact]
    public void Batch_WithNullSource_Should_ThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => ((IEnumerable<int>)null).Batch(2).ToList());
    }

    [Fact]
    public void JoinToString_WithDefaultSeparator_Should_JoinItems()
    {
        Assert.Equal("1, 2, 3", new[] { 1, 2, 3 }.JoinToString());
    }

    [Fact]
    public void JoinToString_WithCustomSeparator_Should_JoinItems()
    {
        Assert.Equal("1|2|3", new[] { 1, 2, 3 }.JoinToString("|"));
    }

    [Fact]
    public void JoinToString_WithFormatter_Should_UseFormatter()
    {
        Assert.Equal("A-B", new[] { "a", "b" }.JoinToString("-", x => x.ToUpperInvariant()));
    }

    [Fact]
    public void JoinToString_WithNullSource_Should_ReturnEmptyString()
    {
        Assert.Equal(string.Empty, ((IEnumerable<int>)null).JoinToString());
    }

    [Fact]
    public void JoinToString_WithEmptySource_Should_ReturnEmptyString()
    {
        Assert.Equal(string.Empty, Array.Empty<int>().JoinToString());
    }

    [Fact]
    public void JoinToString_WithNullItems_Should_FormatAsNull()
    {
        Assert.Equal("a, null, c", new string[] { "a", null, "c" }.JoinToString());
    }

    [Fact]
    public void JoinToString_WithFormatterReturningNull_Should_UseEmptyString()
    {
        Assert.Equal("1--3", new[] { 1, 2, 3 }.JoinToString("-", x => x == 2 ? null : x.ToString()));
    }

    [Fact]
    public void JoinToString_WithNullSeparator_Should_Concatenate()
    {
        Assert.Equal("123", new[] { 1, 2, 3 }.JoinToString(null));
    }

    [Fact]
    public async Task FirstOrDefaultAsync_WithItems_Should_ReturnFirstItem()
    {
        int result = await AsAsyncEnumerable(new[] { 5, 6, 7 }).FirstOrDefaultAsync().WaitAsync(Timeout);
        Assert.Equal(5, result);
    }

    [Fact]
    public async Task FirstOrDefaultAsync_WithEmptySource_Should_ReturnDefault()
    {
        Assert.Equal(0, await AsAsyncEnumerable(Array.Empty<int>()).FirstOrDefaultAsync().WaitAsync(Timeout));
        Assert.Null(await AsAsyncEnumerable(Array.Empty<string>()).FirstOrDefaultAsync().WaitAsync(Timeout));
    }

    [Fact]
    public async Task FirstAsync_WithItems_Should_ReturnFirstItem()
    {
        Assert.Equal(5, await AsAsyncEnumerable(new[] { 5, 6 }).FirstAsync().WaitAsync(Timeout));
    }

    [Fact]
    public async Task FirstAsync_WithEmptySource_Should_ThrowInvalidOperationException()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => AsAsyncEnumerable(Array.Empty<int>()).FirstAsync().WaitAsync(Timeout));
    }

    [Fact]
    public async Task ToListAsync_Should_CollectAllItems()
    {
        var list = await AsAsyncEnumerable(new[] { 1, 2, 3 }).ToListAsync().WaitAsync(Timeout);
        Assert.Equal(new[] { 1, 2, 3 }, list);
        var empty = await AsAsyncEnumerable(Array.Empty<int>()).ToListAsync().WaitAsync(Timeout);
        Assert.Empty(empty);
    }
}
