using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using FzLib.Avalonia.Dialogs;
using FzLib.Avalonia.Tests.Controls;
using Xunit;

namespace FzLib.Avalonia.Tests.Dialogs;

public class PopupDialogContainerTests
{
    [AvaloniaFact]
    public void Close_BeforeShowDialog_ShouldThrowWithHelpfulMessage()
    {
        PopupDialogContainer container = new PopupDialogContainer();

        Exception close = Assert.Throws<Exception>(() => container.Close());
        Exception closeWithResult = Assert.Throws<Exception>(() => container.Close(1));

        Assert.Contains("ShowDialog", close.Message);
        Assert.Contains("ShowDialog", closeWithResult.Message);
    }

    [AvaloniaFact]
    public async Task Close_CalledTwice_ShouldBeIdempotent()
    {
        Grid grid = new Grid();
        Window window = new Window { Width = 300, Height = 300, Content = grid };
        window.Show();
        try
        {
            PopupDialogContainer container = new PopupDialogContainer();
            Task<object> task = container.ShowDialog<object>(grid, new DialogHost());
            UiTestHelper.Pump();

            container.Close(null);
            container.Close(null);

            await task.WaitAsync(TimeSpan.FromSeconds(2));
        }
        finally
        {
            window.Close();
        }
    }
}
