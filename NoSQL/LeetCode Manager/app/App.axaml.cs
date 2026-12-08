using System.Collections.Generic;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

using LeetcodeManager.Views;

namespace LeetcodeManager;

public partial class App : Application
{
    private readonly Stack<object?> _contentStack = new();

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow();
        }

        base.OnFrameworkInitializationCompleted();
    }

    public void NavigateTo(Control page)
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop &&
            desktop.MainWindow is { } window)
        {
            _contentStack.Push(window.Content);
            window.Content = page;
        }
    }

    public void NavigateBack()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop &&
            desktop.MainWindow is { } window &&
            _contentStack.Count > 0)
        {
            window.Content = _contentStack.Pop();
        }
    }
}