using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using FzLib.Avalonia.Dialogs;
using FzLib.Avalonia.Tests.Controls;
using Xunit;

namespace FzLib.Avalonia.Tests.Dialogs;

public class DialogServiceTests
{
    [Fact]
    public void Constructor_WithoutArguments_ShouldUseNullOwnerAndPopupContainer()
    {
        DialogService service = new DialogService();

        Assert.Null(service.DefaultOwner);
        Assert.Equal(DialogContainerType.Popup, service.ContainerType);
    }

    [AvaloniaFact]
    public void Constructor_WithOwner_ShouldStoreTheOwner()
    {
        Window owner = new Window();

        DialogService service = new DialogService(owner);

        Assert.Same(owner, service.DefaultOwner);
        Assert.Equal(DialogContainerType.Popup, service.ContainerType);
    }

    [AvaloniaFact]
    public void Properties_ShouldRoundTrip()
    {
        Window owner = new Window();
        DialogService service = new DialogService();

        service.DefaultOwner = owner;
        service.ContainerType = DialogContainerType.WindowPreferred;

        Assert.Same(owner, service.DefaultOwner);
        Assert.Equal(DialogContainerType.WindowPreferred, service.ContainerType);
    }

    [AvaloniaFact]
    public async Task ShowSelectItemDialog_ShouldForwardExtraButtonParameters()
    {
        Grid grid = new Grid();
        Window window = new Window { Width = 400, Height = 400, Content = grid };
        window.Show();
        try
        {
            UiTestHelper.Pump();
            int commandInvoked = 0;
            DialogService service = new DialogService
            {
                DefaultOwner = window,
                ContainerType = DialogContainerType.Popup
            };

            Task<int?> dialogTask = service.ShowSelectItemDialog(
                "标题",
                new[] { new SelectDialogItem("一") },
                "消息",
                "额外按钮",
                () => commandInvoked++);
            UiTestHelper.Pump();

            PopupDialogContainer container = Assert.Single(grid.Children.OfType<PopupDialogContainer>());
            SelectItemDialog dialog = Assert.IsType<SelectItemDialog>(container.Content);
            Assert.Equal("额外按钮", dialog.SecondaryButtonContent);

            Button secondary = DialogTestHelper.FindButton(dialog, "SecondaryButton");
            Assert.True(secondary.IsVisible);
            DialogTestHelper.Click(secondary);
            Assert.Equal(1, commandInvoked);

            await dialogTask.WaitAsync(TimeSpan.FromSeconds(2));
            await Task.Delay(250);
            UiTestHelper.Pump();
            Assert.Empty(grid.Children.OfType<PopupDialogContainer>());
        }
        finally
        {
            window.Close();
        }
    }
}
