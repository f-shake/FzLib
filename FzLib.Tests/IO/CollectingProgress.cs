using System;
using System.Collections.Generic;

namespace FzLib.Tests.IO;

/// <summary>
/// 同步收集进度的 IProgress 实现，用于断言（线程安全）。
/// </summary>
internal sealed class CollectingProgress<T> : IProgress<T>
{
    private readonly object gate = new();
    private readonly List<T> items = new();

    public Action<T> OnReport { get; set; }

    public void Report(T value)
    {
        lock (gate)
        {
            items.Add(value);
        }

        OnReport?.Invoke(value);
    }

    public T[] Snapshot()
    {
        lock (gate)
        {
            return items.ToArray();
        }
    }
}
