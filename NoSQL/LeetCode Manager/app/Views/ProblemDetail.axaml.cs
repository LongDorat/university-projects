using System;
using System.Linq;

using Avalonia.Controls;
using Avalonia.Interactivity;

using LeetcodeManager.Models;

namespace LeetcodeManager.Views;

public partial class ProblemDetail : UserControl
{
    private readonly Problem _problem = new();

    public ProblemDetail()
    {
        InitializeComponent();
    }

    public ProblemDetail(Problem problem, bool isNew)
        : this()
    {
        _problem = problem;

        HeaderText.Text = isNew ? "New Problem" : "Problem Details";
        DeleteButton.IsVisible = !isNew;

        DifficultyBox.ItemsSource = new[] { "Easy", "Medium", "Hard" };
        DifficultyBox.SelectedItem = string.IsNullOrWhiteSpace(problem.Difficulty)
            ? "Easy"
            : problem.Difficulty;

        NumberUpDown.Value = problem.Number;
        TitleTextBox.Text = problem.Title;
        SlugTextBox.Text = problem.Slug;
        TagsTextBox.Text = string.Join(", ", problem.Tags);
        UrlTextBox.Text = problem.Url;
        DescriptionTextBox.Text = problem.Description;
        IsSolvedCheckBox.IsChecked = problem.IsSolved;
    }

    public event EventHandler<Problem>? Saved;

    public event EventHandler<Problem>? Deleted;

    public event EventHandler? Cancelled;

    private void SaveButton_Click(object? sender, RoutedEventArgs e)
    {
        var isSolved = IsSolvedCheckBox.IsChecked == true;

        var result = new Problem
        {
            Id = _problem.Id,
            Number = (int)(NumberUpDown.Value ?? 0),
            Title = TitleTextBox.Text?.Trim() ?? string.Empty,
            Slug = SlugTextBox.Text?.Trim() ?? string.Empty,
            Difficulty = DifficultyBox.SelectedItem as string ?? "Easy",
            Tags = (TagsTextBox.Text ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList(),
            Url = string.IsNullOrWhiteSpace(UrlTextBox.Text) ? null : UrlTextBox.Text.Trim(),
            Description = DescriptionTextBox.Text?.Trim() ?? string.Empty,
            IsSolved = isSolved,
            CreatedAt = _problem.CreatedAt,
            SolvedAt = isSolved ? _problem.SolvedAt ?? DateTime.UtcNow : null,
        };

        Saved?.Invoke(this, result);
    }

    private void DeleteButton_Click(object? sender, RoutedEventArgs e)
    {
        Deleted?.Invoke(this, _problem);
    }

    private void CancelButton_Click(object? sender, RoutedEventArgs e)
    {
        Cancelled?.Invoke(this, EventArgs.Empty);
    }
}