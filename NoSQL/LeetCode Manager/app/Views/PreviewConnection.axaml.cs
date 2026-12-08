using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Threading.Tasks;

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

using LeetcodeManager.Models;
using LeetcodeManager.Services;

namespace LeetcodeManager.Views;

public partial class PreviewConnection : UserControl, IDisposable
{
    private IDatabaseService? _database;
    private bool _checkingServer;
    private bool _disposed;
    private bool _loaded;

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
        Loaded += OnLoaded;
    }

    public event EventHandler? ReturnRequested;

    public Connection? Connection { get; }

    public IConnectionStore? Store { get; }

    public ObservableCollection<Problem> Problems { get; } = [];

    private async void OnLoaded(object? sender, RoutedEventArgs e)
    {
        if (_loaded)
        {
            return;
        }

        _loaded = true;
        await CheckServerAsync();
    }

    private async void OfflineRefreshButton_Click(object? sender, RoutedEventArgs e)
    {
        await CheckServerAsync();
    }

    private void OfflineReturnButton_Click(object? sender, RoutedEventArgs e)
    {
        ReturnRequested?.Invoke(this, EventArgs.Empty);
    }

    private async void SearchButton_Click(object? sender, RoutedEventArgs e)
    {
        await LoadAsync(SearchBox.Text);
    }

    private async void SearchBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            await LoadAsync(SearchBox.Text);
        }
    }

    private void ProblemsListBox_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (ProblemsListBox.SelectedItem is not Problem problem)
        {
            return;
        }

        ProblemsListBox.SelectedItem = null;
        OpenProblem(problem, isNew: false);
    }

    private void NewButton_Click(object? sender, RoutedEventArgs e)
    {
        OpenProblem(new Problem(), isNew: true);
    }

    private void ReturnButton_Click(object? sender, RoutedEventArgs e)
    {
        ReturnRequested?.Invoke(this, EventArgs.Empty);
    }

    private IDatabaseService? GetDatabase()
    {
        if (_database is not null)
        {
            return _database;
        }

        if (Connection is null)
        {
            return null;
        }

        try
        {
            _database = new MongoDatabase(Connection);
        }
        catch (Exception ex)
        {
            Trace.TraceError($"Failed to create the database client: {ex}");
        }

        return _database;
    }

    private async Task CheckServerAsync()
    {
        if (_checkingServer)
        {
            return;
        }

        _checkingServer = true;
        OfflineRefreshButton.IsEnabled = false;
        OfflineRefreshButton.Content = "Checking...";

        try
        {
            var database = GetDatabase();

            if (database is not null && await database.HealthCheckAsync())
            {
                ServerOfflineOverlay.IsVisible = false;
                await LoadAsync(SearchBox.Text);
                return;
            }

            ServerOfflineOverlay.IsVisible = true;
        }
        catch (Exception ex)
        {
            Trace.TraceError($"Server health check failed: {ex}");
            ServerOfflineOverlay.IsVisible = true;
        }
        finally
        {
            OfflineRefreshButton.Content = "Refresh";
            OfflineRefreshButton.IsEnabled = true;
            _checkingServer = false;
        }
    }

    private async Task LoadAsync(string? query)
    {
        var database = GetDatabase();
        if (database is null)
        {
            return;
        }

        try
        {
            var problems = string.IsNullOrWhiteSpace(query)
                ? await database.GetAllAsync()
                : await database.SearchAsync(query);

            Problems.Clear();
            foreach (var problem in problems)
            {
                Problems.Add(problem);
            }
        }
        catch (Exception ex)
        {
            Trace.TraceError($"Failed to load problems: {ex}");
        }
    }

    private void OpenProblem(Problem problem, bool isNew)
    {
        var view = new ProblemDetail(problem, isNew);
        view.Saved += async (_, saved) => await SaveProblemAsync(saved);
        view.Deleted += async (_, deleted) => await DeleteProblemAsync(deleted);
        view.Cancelled += (_, _) => CloseProblemOverlay();

        ProblemOverlayHost.Content = view;
        ProblemOverlay.IsVisible = true;
    }

    private async Task SaveProblemAsync(Problem problem)
    {
        var database = GetDatabase();
        if (database is null)
        {
            return;
        }

        try
        {
            if (string.IsNullOrEmpty(problem.Id))
            {
                await database.InsertAsync(problem);
            }
            else
            {
                await database.UpdateAsync(problem);
            }

            CloseProblemOverlay();
            await LoadAsync(SearchBox.Text);
        }
        catch (Exception ex)
        {
            Trace.TraceError($"Failed to save problem: {ex}");
        }
    }

    private async Task DeleteProblemAsync(Problem problem)
    {
        if (string.IsNullOrEmpty(problem.Id))
        {
            return;
        }

        var database = GetDatabase();
        if (database is null)
        {
            return;
        }

        try
        {
            await database.DeleteAsync(problem.Id);
            CloseProblemOverlay();
            await LoadAsync(SearchBox.Text);
        }
        catch (Exception ex)
        {
            Trace.TraceError($"Failed to delete problem: {ex}");
        }
    }

    private void CloseProblemOverlay()
    {
        ProblemOverlay.IsVisible = false;
        ProblemOverlayHost.Content = null;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Loaded -= OnLoaded;
        ReturnRequested = null;
        DataContext = null;
    }
}