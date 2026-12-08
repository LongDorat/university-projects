using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using LeetcodeManager.Models;
using LeetcodeManager.Services;

namespace LeetcodeManager.Views;

public partial class PreviewConnection : UserControl, IDisposable
{
    private bool _disposed;

    public PreviewConnection()
    {
        InitializeComponent();
    }

    public PreviewConnection(Connection connection, IConnectionStore? store = null)
        : this()
    {
        Connection = connection;
        Store = store;
        DataContext = this;
    }

    public event EventHandler? ReturnRequested;

    public Connection? Connection { get; }

    public IConnectionStore? Store { get; }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        ReturnRequested = null;
        DataContext = null;
    }

    private void ReturnButton_Click(object? sender, RoutedEventArgs e)
    {
        ReturnRequested?.Invoke(this, EventArgs.Empty);
    }
}
