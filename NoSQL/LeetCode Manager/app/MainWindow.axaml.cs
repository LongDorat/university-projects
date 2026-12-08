using System;
using System.Collections.ObjectModel;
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

    private async void NewConnectionButton_Click(object? sender, RoutedEventArgs e)
    {
        var dialog = CreateDialog("New Connection");
        var view = new NewConnection();
        view.Saved += (_, connection) =>
        {
            Connections.Add(connection);
            _store?.Save(Connections);
            dialog.Close();
        };
        view.Cancelled += (_, _) => dialog.Close();
        dialog.Content = view;

        await dialog.ShowDialog(this);
    }

    private async void EditButton_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: Connection existing })
        {
            return;
        }

        var dialog = CreateDialog("Edit Connection");
        var view = new NewConnection(existing);
        view.Saved += (_, updated) =>
        {
            var index = Connections.IndexOf(existing);
            if (index >= 0)
            {
                Connections[index] = updated;
                _store?.Save(Connections);
            }

            dialog.Close();
        };
        view.Cancelled += (_, _) => dialog.Close();
        dialog.Content = view;

        await dialog.ShowDialog(this);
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

    private static Window CreateDialog(string title) => new()
    {
        Title = title,
        Width = 420,
        CanResize = false,
        SizeToContent = SizeToContent.Height,
        WindowStartupLocation = WindowStartupLocation.CenterOwner,
        ShowInTaskbar = false,
    };
}
