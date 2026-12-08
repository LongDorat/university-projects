using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using LeetcodeManager.Models;
using LeetcodeManager.Services;
using LeetcodeManager.Views;

namespace LeetcodeManager;

public partial class MainWindow : Window
{
    private readonly IConnectionStore? _store;

    public MainWindow()
    {
        InitializeComponent();

        if (!Design.IsDesignMode)
        {
            _store = new ConnectionStore();
            Connections = new ObservableCollection<Connection>(_store.Load());
        }

        DataContext = this;
    }

    public ObservableCollection<Connection> Connections { get; private set; } = [];

    private void ConnectionsListBox_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (ConnectionsListBox.SelectedItem is not Connection connection)
        {
            return;
        }

        ConnectionsListBox.SelectedItem = null;

        if (Application.Current is not App app)
        {
            return;
        }

        PreviewConnection preview;
        try
        {
            preview = new PreviewConnection(connection, _store);
        }
        catch (Exception ex)
        {
            Trace.TraceError($"Failed to open connection preview: {ex}");
            return;
        }

        preview.ReturnRequested += (_, _) =>
        {
            app.NavigateBack();
            preview.Dispose();
        };
        app.NavigateTo(preview);
    }

    private void NewConnectionButton_Click(object? sender, RoutedEventArgs e)
    {
        var view = new NewConnection();
        view.Saved += (_, connection) =>
        {
            Connections.Add(connection);
            _store?.Save(Connections);
            CloseConnectionOverlay();
        };
        view.Cancelled += (_, _) => CloseConnectionOverlay();
        ShowConnectionOverlay(view);
    }

    private void EditButton_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: Connection existing })
        {
            return;
        }

        var view = new NewConnection(existing);
        view.Saved += (_, updated) =>
        {
            var index = Connections.IndexOf(existing);
            if (index >= 0)
            {
                Connections[index] = updated;
                _store?.Save(Connections);
            }

            CloseConnectionOverlay();
        };
        view.Cancelled += (_, _) => CloseConnectionOverlay();
        ShowConnectionOverlay(view);
    }

    private void DeleteButton_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: Connection connection })
        {
            return;
        }

        Connections.Remove(connection);
        _store?.Save(Connections);
    }

    private void ShowConnectionOverlay(NewConnection view)
    {
        ConnectionOverlayHost.Content = view;
        ConnectionOverlay.IsVisible = true;
    }

    private void CloseConnectionOverlay()
    {
        ConnectionOverlay.IsVisible = false;
        ConnectionOverlayHost.Content = null;
    }
}
