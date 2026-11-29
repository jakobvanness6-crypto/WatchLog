using System.Windows;

namespace Watchlog.App.Pages;

/// <summary>One page of the window (Home, Time saved, ...).</summary>
public interface IPage
{
    /// <summary>Builds the page from a fresh read of Watchlog's files.</summary>
    UIElement Build(AppData data, MainWindow window);

    /// <summary>False for pages that fill the window and scroll inside (the journal).</summary>
    bool Scrolls => true;

    /// <summary>Redraw every 20 seconds with new numbers.</summary>
    bool AutoRefresh => true;

    /// <summary>Raised when the page wants to be drawn again (a tab was picked).</summary>
    event EventHandler? Changed;
}
