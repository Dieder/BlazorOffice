namespace BlazorOffice.Components.Layout;

public sealed class NavigationMenuState
{
    public bool IsCollapsed { get; private set; }

    public void Toggle()
    {
        IsCollapsed = !IsCollapsed;
    }
}
