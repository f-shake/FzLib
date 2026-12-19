using Xunit;

namespace FzLib.Avalonia.Tests.Converters;

/// <summary>
/// Avalonia 无头测试会话在多个测试集合并行初始化时会争用 Dispatcher。
/// 本组测试都使用 [AvaloniaFact]，因此放到同一非并行集合中串行执行。
/// </summary>
[CollectionDefinition("AvaloniaConverters", DisableParallelization = true)]
public sealed class AvaloniaConvertersCollectionDefinition
{
}
