using BlazorOffice.Components.Layout;
using Xunit;

namespace BlazorOffice.Tests;

public class NavigationMenuStateTests
{
    [Fact]
    public void ToggleCollapsesAndRestoresNavigation()
    {
        var state = new NavigationMenuState();

        Assert.False(state.IsCollapsed);

        state.Toggle();
        Assert.True(state.IsCollapsed);

        state.Toggle();
        Assert.False(state.IsCollapsed);
    }
}
