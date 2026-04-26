using System.Collections.ObjectModel;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using SpotWin.Interop;
using SpotWin.Models;
using SpotWin.Services;
using Windows.Graphics;
using Windows.System;
using Windows.UI;
using WinRT.Interop;

namespace SpotWin.Views;

public sealed class SearchWindow : Window
{
    private const int WindowWidth = 760;
    private const int WindowHeight = 430;

    private readonly SearchIndexService _searchIndexService;
    private readonly ObservableCollection<SearchResult> _results = new();
    private readonly Grid _rootHost;
    private readonly Border _searchSurface;
    private readonly TextBox _searchBox;
    private readonly ListView _resultsList;
    private readonly IntPtr _hwnd;
    private readonly AppWindow _appWindow;
    private bool _isVisible;
    private bool _isClosingForExit;

    public SearchWindow(SearchIndexService searchIndexService)
    {
        _searchIndexService = searchIndexService;

        (_rootHost, _searchSurface, _searchBox, _resultsList) = CreateContent();
        Content = _rootHost;

        _hwnd = WindowNative.GetWindowHandle(this);
        var windowId = Win32Interop.GetWindowIdFromWindow(_hwnd);
        _appWindow = AppWindow.GetFromWindowId(windowId);

        SystemBackdrop = new MicaBackdrop { Kind = MicaKind.BaseAlt };

        ConfigureWindow();
        Activated += OnActivated;
        _appWindow.Closing += OnAppWindowClosing;
    }

    public void ShowLauncher()
    {
        _isVisible = true;

        CenterOnActiveMonitor();
        NativeMethods.SetWindowPos(
            _hwnd,
            NativeMethods.HWND_TOPMOST,
            0,
            0,
            0,
            0,
            NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_SHOWWINDOW);

        NativeMethods.ShowWindow(_hwnd, NativeMethods.SW_SHOWNORMAL);
        Activate();
        NativeMethods.SetForegroundWindow(_hwnd);

        _searchBox.Text = string.Empty;
        RefreshResults();

        _searchSurface.Opacity = 1;

        _rootHost.DispatcherQueue.TryEnqueue(() =>
        {
            _searchBox.Focus(FocusState.Programmatic);
            _searchBox.SelectAll();
        });
    }

    public void HideLauncher(bool animated = true)
    {
        if (!_isVisible)
        {
            return;
        }

        _isVisible = false;

        HideWindow();
    }

    private void ConfigureWindow()
    {
        Title = "SpotWin";
        ExtendsContentIntoTitleBar = true;

        if (_appWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.SetBorderAndTitleBar(false, false);
            presenter.IsResizable = false;
            presenter.IsMaximizable = false;
            presenter.IsMinimizable = false;
        }

        var style = NativeMethods.GetWindowLongPtr(_hwnd, NativeMethods.GWL_EXSTYLE).ToInt64();
        style |= NativeMethods.WS_EX_TOOLWINDOW;
        style &= ~NativeMethods.WS_EX_APPWINDOW;
        NativeMethods.SetWindowLongPtr(_hwnd, NativeMethods.GWL_EXSTYLE, new IntPtr(style));

        var cornerPreference = NativeMethods.DWMWCP_ROUND;
        NativeMethods.DwmSetWindowAttribute(
            _hwnd,
            NativeMethods.DWMWA_WINDOW_CORNER_PREFERENCE,
            ref cornerPreference,
            sizeof(int));

        _appWindow.Resize(new SizeInt32(WindowWidth, WindowHeight));
        HideWindow();
    }

    private void CenterOnActiveMonitor()
    {
        var monitor = NativeMethods.MonitorFromWindow(
            NativeMethods.GetForegroundWindow(),
            NativeMethods.MONITOR_DEFAULTTONEAREST);

        if (monitor == IntPtr.Zero && NativeMethods.GetCursorPos(out var cursor))
        {
            monitor = NativeMethods.MonitorFromPoint(cursor, NativeMethods.MONITOR_DEFAULTTONEAREST);
        }

        if (monitor == IntPtr.Zero)
        {
            _appWindow.Resize(new SizeInt32(WindowWidth, WindowHeight));
            return;
        }

        var info = new NativeMethods.MonitorInfo
        {
            CbSize = System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.MonitorInfo>()
        };

        if (!NativeMethods.GetMonitorInfo(monitor, ref info))
        {
            _appWindow.Resize(new SizeInt32(WindowWidth, WindowHeight));
            return;
        }

        var x = info.RcWork.Left + (info.RcWork.Width - WindowWidth) / 2;
        var y = info.RcWork.Top + Math.Max(80, (info.RcWork.Height - WindowHeight) / 5);
        _appWindow.MoveAndResize(new RectInt32(x, y, WindowWidth, WindowHeight));
    }

    private void OnActivated(object sender, WindowActivatedEventArgs args)
    {
        if (_isVisible && args.WindowActivationState == WindowActivationState.Deactivated)
        {
            HideLauncher();
        }
    }

    private void OnAppWindowClosing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        if (_isClosingForExit)
        {
            return;
        }

        args.Cancel = true;
        HideLauncher(animated: false);
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        RefreshResults();
    }

    private void SearchBox_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        switch (e.Key)
        {
            case VirtualKey.Escape:
                HideLauncher();
                e.Handled = true;
                break;
            case VirtualKey.Enter:
                ExecuteSelected();
                e.Handled = true;
                break;
            case VirtualKey.Down:
                MoveSelection(1);
                e.Handled = true;
                break;
            case VirtualKey.Up:
                MoveSelection(-1);
                e.Handled = true;
                break;
        }
    }

    private void ResultsList_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Escape)
        {
            HideLauncher();
            e.Handled = true;
        }
        else if (e.Key == VirtualKey.Enter)
        {
            ExecuteSelected();
            e.Handled = true;
        }
    }

    private void ResultsList_ItemClick(object sender, ItemClickEventArgs e)
    {
        if (GetResult(e.ClickedItem) is { } result)
        {
            Execute(result);
        }
    }

    private void RefreshResults()
    {
        var results = _searchIndexService.Search(_searchBox.Text);
        _results.Clear();
        _resultsList.Items.Clear();

        foreach (var result in results)
        {
            _results.Add(result);
            _resultsList.Items.Add(CreateResultItem(result));
        }

        _resultsList.SelectedIndex = _results.Count > 0 ? 0 : -1;
    }

    private void MoveSelection(int offset)
    {
        if (_results.Count == 0)
        {
            return;
        }

        var current = _resultsList.SelectedIndex < 0 ? 0 : _resultsList.SelectedIndex;
        var next = Math.Clamp(current + offset, 0, _results.Count - 1);
        _resultsList.SelectedIndex = next;
        _resultsList.ScrollIntoView(_resultsList.Items[next]);
    }

    private void ExecuteSelected()
    {
        if (GetResult(_resultsList.SelectedItem) is { } selected)
        {
            Execute(selected);
        }
    }

    private void Execute(SearchResult result)
    {
        HideLauncher(animated: false);
        result.Launch();
    }

    private void HideWindow()
    {
        NativeMethods.ShowWindow(_hwnd, NativeMethods.SW_HIDE);
    }

    public new void Close()
    {
        _isClosingForExit = true;
        base.Close();
    }

    private (Grid Root, Border Surface, TextBox SearchBox, ListView ResultsList) CreateContent()
    {
        var root = new Grid
        {
            Background = new SolidColorBrush(Colors.Transparent)
        };

        var surface = new Border
        {
            Margin = new Thickness(1),
            Padding = new Thickness(18, 14, 18, 14),
            Background = GetBrush("SpotWinSurfaceBrush", Color.FromArgb(224, 249, 249, 249)),
            BorderBrush = GetBrush("SpotWinStrokeBrush", Color.FromArgb(51, 0, 0, 0)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(18),
            Opacity = 1
        };

        var mainGrid = new Grid
        {
            RowSpacing = 12
        };
        mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var header = new Grid
        {
            ColumnSpacing = 12
        };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(32) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var searchIcon = new FontIcon
        {
            FontFamily = new FontFamily("Segoe MDL2 Assets"),
            FontSize = 17,
            Foreground = GetBrush("SpotWinSecondaryTextBrush", Color.FromArgb(153, 0, 0, 0)),
            Glyph = "\uE721"
        };
        Grid.SetColumn(searchIcon, 0);

        var searchBox = new TextBox
        {
            Padding = new Thickness(0),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center,
            Background = new SolidColorBrush(Colors.Transparent),
            BorderThickness = new Thickness(0),
            FontSize = 22,
            PlaceholderText = "Buscar"
        };
        searchBox.TextChanged += SearchBox_TextChanged;
        searchBox.KeyDown += SearchBox_KeyDown;
        Grid.SetColumn(searchBox, 1);

        header.Children.Add(searchIcon);
        header.Children.Add(searchBox);

        var resultsList = new ListView
        {
            IsItemClickEnabled = true,
            SelectionMode = ListViewSelectionMode.Single
        };
        resultsList.ItemClick += ResultsList_ItemClick;
        resultsList.KeyDown += ResultsList_KeyDown;
        Grid.SetRow(resultsList, 1);

        mainGrid.Children.Add(header);
        mainGrid.Children.Add(resultsList);
        surface.Child = mainGrid;
        root.Children.Add(surface);

        return (root, surface, searchBox, resultsList);
    }

    private ListViewItem CreateResultItem(SearchResult result)
    {
        var row = new Grid
        {
            Height = 58,
            Padding = new Thickness(6, 4, 6, 4),
            ColumnSpacing = 12
        };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(42) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var iconHost = new Border
        {
            Width = 34,
            Height = 34,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Background = GetBrush("SpotWinControlFillBrush", Color.FromArgb(18, 0, 0, 0)),
            CornerRadius = new CornerRadius(7),
            Child = new FontIcon
            {
                FontFamily = new FontFamily("Segoe MDL2 Assets"),
                FontSize = 15,
                Glyph = result.IconGlyph
            }
        };
        Grid.SetColumn(iconHost, 0);

        var textStack = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Spacing = 2
        };
        textStack.Children.Add(new TextBlock
        {
            FontSize = 15,
            Text = result.Title,
            TextTrimming = TextTrimming.CharacterEllipsis
        });
        textStack.Children.Add(new TextBlock
        {
            FontSize = 12,
            Foreground = GetBrush("SpotWinSecondaryTextBrush", Color.FromArgb(153, 0, 0, 0)),
            Text = result.Subtitle,
            TextTrimming = TextTrimming.CharacterEllipsis
        });
        Grid.SetColumn(textStack, 1);

        var kindLabel = new TextBlock
        {
            MinWidth = 64,
            Margin = new Thickness(12, 0, 4, 0),
            VerticalAlignment = VerticalAlignment.Center,
            FontSize = 12,
            Foreground = GetBrush("SpotWinSecondaryTextBrush", Color.FromArgb(153, 0, 0, 0)),
            Text = result.KindLabel,
            TextAlignment = TextAlignment.Right
        };
        Grid.SetColumn(kindLabel, 2);

        row.Children.Add(iconHost);
        row.Children.Add(textStack);
        row.Children.Add(kindLabel);

        return new ListViewItem
        {
            Content = row,
            Tag = result,
            Padding = new Thickness(0)
        };
    }

    private static SearchResult? GetResult(object? item)
    {
        return item switch
        {
            ListViewItem { Tag: SearchResult result } => result,
            SearchResult result => result,
            _ => null
        };
    }

    private static Brush GetBrush(string key, Color fallback)
    {
        return Application.Current.Resources.TryGetValue(key, out var resource) && resource is Brush brush
            ? brush
            : new SolidColorBrush(fallback);
    }
}
