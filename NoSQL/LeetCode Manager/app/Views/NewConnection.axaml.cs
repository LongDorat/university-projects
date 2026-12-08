using System;

using Avalonia.Controls;
using Avalonia.Interactivity;

using LeetcodeManager.Models;

namespace LeetcodeManager.Views;

public partial class NewConnection : UserControl
{
    public NewConnection()
        : this(null)
    {
    }

    public NewConnection(Connection? existing)
    {
        InitializeComponent();

        if (existing is null)
        {
            return;
        }

        HeaderText.Text = "Edit Connection";
        UrlTextBox.Text = existing.Url;
        PortUpDown.Value = existing.Port;
        UserNameTextBox.Text = existing.UserName;
        PasswordTextBox.Text = existing.Password;
    }

    public event EventHandler<Connection>? Saved;

    public event EventHandler? Cancelled;

    private void SaveButton_Click(object? sender, RoutedEventArgs e)
    {
        var connection = new Connection
        {
            Url = UrlTextBox.Text ?? string.Empty,
            Port = (int)(PortUpDown.Value ?? 0),
            UserName = string.IsNullOrWhiteSpace(UserNameTextBox.Text) ? null : UserNameTextBox.Text,
            Password = string.IsNullOrWhiteSpace(PasswordTextBox.Text) ? null : PasswordTextBox.Text,
        };

        Saved?.Invoke(this, connection);
    }

    private void CancelButton_Click(object? sender, RoutedEventArgs e)
    {
        Cancelled?.Invoke(this, EventArgs.Empty);
    }
}