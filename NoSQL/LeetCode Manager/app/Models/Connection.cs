namespace LeetcodeManager.Models;

public class Connection
{
    public string Url { get; set; } = string.Empty;
    public int Port { get; set; }
    public string? UserName { get; set; }
    public string? Password { get; set; }
}
