using System;
using FzLib.Avalonia.Dialogs;
using Xunit;

namespace FzLib.Avalonia.Tests.Dialogs;

public class DialogItemTests
{
    [Fact]
    public void DialogItemBase_DefaultConstructor_ShouldUseNullTitlesAndTags()
    {
        SampleItem item = new SampleItem();

        Assert.Null(item.Title);
        Assert.Null(item.Detail);
        Assert.Null(item.Tag);
    }

    [Fact]
    public void DialogItemBase_TitleAndDetailConstructor_ShouldSetBoth()
    {
        SampleItem item = new SampleItem("标题", "详情");

        Assert.Equal("标题", item.Title);
        Assert.Equal("详情", item.Detail);
    }

    [Fact]
    public void DialogItemBase_TitleOnlyConstructor_ShouldLeaveDetailNull()
    {
        SampleItem item = new SampleItem("标题");

        Assert.Equal("标题", item.Title);
        Assert.Null(item.Detail);
    }

    [Fact]
    public void DialogItemBase_Properties_ShouldBeSettable()
    {
        SampleItem item = new SampleItem();
        object tag = new object();

        item.Title = "新标题";
        item.Detail = "新详情";
        item.Tag = tag;

        Assert.Equal("新标题", item.Title);
        Assert.Equal("新详情", item.Detail);
        Assert.Same(tag, item.Tag);
    }

    [Fact]
    public void CheckDialogItem_Defaults_ShouldBeUncheckedAndEnabled()
    {
        CheckDialogItem item = new CheckDialogItem("标题");

        Assert.False(item.IsChecked);
        Assert.True(item.IsEnabled);
        Assert.Null(item.Detail);
    }

    [Fact]
    public void CheckDialogItem_FourArgumentConstructor_ShouldSetEnabledAndChecked()
    {
        CheckDialogItem item = new CheckDialogItem("标题", "详情", false, true);

        Assert.Equal("标题", item.Title);
        Assert.Equal("详情", item.Detail);
        Assert.False(item.IsEnabled);
        Assert.True(item.IsChecked);
    }

    [Fact]
    public void CheckDialogItem_SettingIsChecked_ShouldRaiseEventOnlyWhenValueChanges()
    {
        CheckDialogItem item = new CheckDialogItem("标题");
        int raised = 0;
        object sender = null;
        item.IsCheckedChanged += (s, e) =>
        {
            raised++;
            sender = s;
        };

        item.IsChecked = false;
        Assert.Equal(0, raised);

        item.IsChecked = true;
        Assert.Equal(1, raised);
        Assert.Same(item, sender);

        item.IsChecked = true;
        Assert.Equal(1, raised);

        item.IsChecked = false;
        Assert.Equal(2, raised);
    }

    [Fact]
    public void SelectDialogItem_Constructor_ShouldStoreSelectAction()
    {
        int invoked = 0;
        Action action = () => invoked++;
        SelectDialogItem item = new SelectDialogItem("标题", "详情", action);

        Assert.Equal("标题", item.Title);
        Assert.Equal("详情", item.Detail);
        Assert.Same(action, item.SelectAction);

        item.SelectAction();
        Assert.Equal(1, invoked);
    }

    [Fact]
    public void SelectDialogItem_TitleOnlyConstructor_ShouldLeaveActionAndDetailNull()
    {
        SelectDialogItem item = new SelectDialogItem("标题");

        Assert.Equal("标题", item.Title);
        Assert.Null(item.Detail);
        Assert.Null(item.SelectAction);
    }

    private sealed class SampleItem : DialogItemBase
    {
        public SampleItem()
        {
        }

        public SampleItem(string title) : base(title)
        {
        }

        public SampleItem(string title, string detail) : base(title, detail)
        {
        }
    }
}
