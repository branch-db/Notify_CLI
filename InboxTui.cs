using Spectre.Console;

namespace gh_inbox;

public class InboxTui
{
    private readonly GitHubApi _api = new();
    private List<GitHubNotification> _notifications = new();
    private int _selectedIndex = 0;
    private int _scrollOffset = 0;
    private NotificationFilter _filter = new();
    private bool _needsRefresh = true;
    private string _statusMessage = "";
    private DateTime _lastRefresh = DateTime.MinValue;

    public async Task RunAsync()
    {
        if (!await _api.EnsureAuthenticatedAsync())
        {
            AnsiConsole.MarkupLine("[red]Error: Not authenticated with GitHub CLI.[/]");
            AnsiConsole.MarkupLine("Run [yellow]gh auth login[/] first.");
            return;
        }

        Console.Clear();
        Console.CursorVisible = false;

        try
        {
            while (true)
            {
                if (_needsRefresh || DateTime.UtcNow - _lastRefresh > TimeSpan.FromMinutes(1))
                {
                    await RefreshNotificationsAsync();
                }

                Render();

                if (!Console.KeyAvailable)
                {
                    await Task.Delay(50);
                    continue;
                }

                var key = Console.ReadKey(intercept: true);
                var handled = await HandleKeyAsync(key);
                if (!handled)
                    break;
            }
        }
        finally
        {
            Console.CursorVisible = true;
            Console.Clear();
        }
    }

    private async Task RefreshNotificationsAsync()
    {
        _statusMessage = "Loading...";
        Render();

        try
        {
            _notifications = await _api.GetNotificationsAsync(_filter);
            _lastRefresh = DateTime.UtcNow;
            _needsRefresh = false;
            _statusMessage = $"Updated {_lastRefresh:HH:mm:ss}";

            if (_selectedIndex >= _notifications.Count)
            {
                _selectedIndex = Math.Max(0, _notifications.Count - 1);
            }
        }
        catch (Exception ex)
        {
            _statusMessage = $"Error: {ex.Message}";
        }
    }

    private void Render()
    {
        var width = Console.WindowWidth;
        var height = Console.WindowHeight;

        Console.SetCursorPosition(0, 0);

        // Header
        var unreadCount = _notifications.Count(n => n.Unread);
        var header = $" GitHub Inbox  |  {_notifications.Count} notifications  |  {unreadCount} unread  |  Filter: {GetFilterSummary()}";
        var headerLine = header.PadRight(width).Substring(0, Math.Min(header.Length, width));
        AnsiConsole.Markup($"[black on dodgerblue1]{EscapeMarkup(headerLine)}[/]");
        Console.WriteLine();

        // Separator
        AnsiConsole.Write(new string('─', width));
        Console.WriteLine();

        var listHeight = height - 4; // header + sep + status + help
        var visibleCount = Math.Min(listHeight, _notifications.Count);

        if (_notifications.Count == 0)
        {
            var msg = "  No notifications found.";
            AnsiConsole.MarkupLine($"[grey]{EscapeMarkup(msg)}[/]");
            AnsiConsole.MarkupLine($"[grey]  Press 'r' to refresh, 'f' for filters, 'q' to quit.[/]");
        }
        else
        {
            // Adjust scroll offset
            if (_selectedIndex < _scrollOffset)
                _scrollOffset = _selectedIndex;
            if (_selectedIndex >= _scrollOffset + visibleCount)
                _scrollOffset = _selectedIndex - visibleCount + 1;

            for (int i = _scrollOffset; i < Math.Min(_scrollOffset + visibleCount, _notifications.Count); i++)
            {
                var n = _notifications[i];
                RenderNotificationRow(n, i == _selectedIndex, width);
            }
        }

        // Clear remaining lines
        for (int i = _notifications.Count - _scrollOffset; i < listHeight; i++)
        {
            Console.WriteLine(new string(' ', width));
        }

        // Status line
        AnsiConsole.Write(new string('─', width));
        Console.WriteLine();
        var status = $" {_statusMessage}".PadRight(width).Substring(0, Math.Min(width, $" {_statusMessage}".Length));
        AnsiConsole.Markup($"[grey]{EscapeMarkup(status)}[/]");
        Console.WriteLine();

        // Help line
        var help = " [r] read  [R] read all  [u] unsub  [o] open  [f] filter  [?] help  [q] quit".PadRight(width);
        AnsiConsole.Markup($"[grey]{EscapeMarkup(help.Substring(0, Math.Min(width, help.Length)))}[/]");
    }

    private void RenderNotificationRow(GitHubNotification n, bool selected, int width)
    {
        var unreadIndicator = n.Unread ? "[bold]●[/]" : " ";
        var typeEmoji = n.TypeEmoji;
        var reasonEmoji = n.ReasonEmoji;
        var repo = n.Repository?.FullName ?? "unknown";
        var subjectType = n.SubjectType;
        var title = Truncate(n.Subject?.Title ?? "(no title)", 50);
        var timeAgo = n.TimeAgo;
        var reason = n.Reason;

        var row = $" {unreadIndicator} {typeEmoji} {EscapeMarkup(repo),-30} {subjectType,4} {EscapeMarkup(title),-50} {reasonEmoji} {reason,-18} {timeAgo,8}";

        if (selected)
        {
            AnsiConsole.Markup($"[black on white]{row.PadRight(width).Substring(0, Math.Min(width, row.Length))}[/]");
        }
        else if (n.Unread)
        {
            AnsiConsole.Markup(row.PadRight(width).Substring(0, Math.Min(width, row.Length)));
        }
        else
        {
            AnsiConsole.Markup($"[grey]{row.PadRight(width).Substring(0, Math.Min(width, row.Length))}[/]");
        }
        Console.WriteLine();
    }

    private async Task<bool> HandleKeyAsync(ConsoleKeyInfo key)
    {
        switch (key.Key)
        {
            case ConsoleKey.J:
            case ConsoleKey.DownArrow:
                if (_selectedIndex < _notifications.Count - 1)
                    _selectedIndex++;
                return true;

            case ConsoleKey.K:
            case ConsoleKey.UpArrow:
                if (_selectedIndex > 0)
                    _selectedIndex--;
                return true;

            case ConsoleKey.G:
                if (key.Modifiers == ConsoleModifiers.Shift)
                    _selectedIndex = Math.Max(0, _notifications.Count - 1);
                else
                    _selectedIndex = 0;
                return true;

            case ConsoleKey.R:
                if (key.Modifiers == ConsoleModifiers.Shift)
                {
                    await MarkAllVisibleAsReadAsync();
                }
                else if (_notifications.Count > 0)
                {
                    await MarkAsReadAsync(_selectedIndex);
                }
                return true;

            case ConsoleKey.U:
                if (_notifications.Count > 0)
                    await UnsubscribeAsync(_selectedIndex);
                return true;

            case ConsoleKey.O:
                if (_notifications.Count > 0)
                    OpenInBrowser(_selectedIndex);
                return true;

            case ConsoleKey.P:
                if (_notifications.Count > 0)
                    await ShowPreviewAsync(_selectedIndex);
                return true;

            case ConsoleKey.F:
                await ShowFilterMenuAsync();
                return true;

            case ConsoleKey.H:
            case ConsoleKey.Oem2: // ?
                if (key.KeyChar == '?')
                    ShowHelp();
                return true;

            case ConsoleKey.Q:
            case ConsoleKey.Escape:
                return false;

            case ConsoleKey.C:
                if (key.Modifiers == ConsoleModifiers.Control)
                    return false;
                return true;

            default:
                return true;
        }
    }

    private async Task MarkAsReadAsync(int index)
    {
        var n = _notifications[index];
        _statusMessage = "Marking as read...";
        Render();

        var success = await _api.MarkAsReadAsync(n.Id);
        if (success)
        {
            n.Unread = false;
            _statusMessage = "Marked as read";
        }
        else
        {
            _statusMessage = "Failed to mark as read";
        }
    }

    private async Task MarkAllVisibleAsReadAsync()
    {
        _statusMessage = "Marking all visible as read...";
        Render();

        var unread = _notifications.Where(n => n.Unread).ToList();
        int successCount = 0;
        foreach (var n in unread)
        {
            if (await _api.MarkAsReadAsync(n.Id))
            {
                n.Unread = false;
                successCount++;
            }
        }
        _statusMessage = $"Marked {successCount}/{unread.Count} as read";
    }

    private async Task UnsubscribeAsync(int index)
    {
        var n = _notifications[index];
        _statusMessage = "Unsubscribing...";
        Render();

        var success = await _api.UnsubscribeAsync(n.Id);
        if (success)
        {
            _notifications.RemoveAt(index);
            if (_selectedIndex >= _notifications.Count)
                _selectedIndex = Math.Max(0, _notifications.Count - 1);
            _statusMessage = "Unsubscribed";
        }
        else
        {
            _statusMessage = "Failed to unsubscribe";
        }
    }

    private void OpenInBrowser(int index)
    {
        var n = _notifications[index];
        var url = n.HtmlUrl;
        if (string.IsNullOrEmpty(url))
        {
            _statusMessage = "No URL available";
            return;
        }

        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            };
            System.Diagnostics.Process.Start(psi);
            _statusMessage = "Opened in browser";
        }
        catch
        {
            _statusMessage = "Could not open browser";
        }
    }

    private Task ShowPreviewAsync(int index)
    {
        var n = _notifications[index];

        AnsiConsole.Clear();
        AnsiConsole.Write(new Rule($"[blue]{EscapeMarkup(n.Repository?.FullName ?? "unknown")}[/]") { Justification = Justify.Left });
        AnsiConsole.WriteLine();

        AnsiConsole.MarkupLine($"[bold]{n.TypeEmoji} {EscapeMarkup(n.Subject?.Title ?? "(no title)")}[/]");
        AnsiConsole.MarkupLine($"[grey]{n.SubjectType} #{ExtractNumber(n.Subject?.Url)}  |  {n.ReasonEmoji} {n.Reason}  |  {n.TimeAgo}[/]");
        AnsiConsole.WriteLine();

        AnsiConsole.MarkupLine($"[grey]Repository:[/] {EscapeMarkup(n.Repository?.FullName ?? "unknown")}");
        AnsiConsole.MarkupLine($"[grey]URL:[/] {EscapeMarkup(n.HtmlUrl)}");
        AnsiConsole.WriteLine();

        AnsiConsole.MarkupLine("[grey]Press any key to return...[/]");
        Console.ReadKey(intercept: true);
        Console.Clear();
        return Task.CompletedTask;
    }

    private Task ShowFilterMenuAsync()
    {
        AnsiConsole.Clear();
        AnsiConsole.Write(new Rule("[yellow]Filters[/]") { Justification = Justify.Center });
        AnsiConsole.WriteLine();

        var choices = new[]
        {
            "All notifications",
            "Unread only",
            "Pull Requests only",
            "Issues only",
            "Mentions",
            "Review requested",
            "Assigned",
            "Team mentions",
            "Clear all filters"
        };

        var choice = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title("Select a filter")
                .AddChoices(choices)
                .HighlightStyle(new Style(Color.Yellow)));

        switch (choice)
        {
            case "All notifications":
                _filter = new NotificationFilter();
                break;
            case "Unread only":
                _filter = new NotificationFilter { Unread = true };
                break;
            case "Pull Requests only":
                _filter = new NotificationFilter { Type = "PullRequest" };
                break;
            case "Issues only":
                _filter = new NotificationFilter { Type = "Issue" };
                break;
            case "Mentions":
                _filter = new NotificationFilter { Reason = "mention" };
                break;
            case "Review requested":
                _filter = new NotificationFilter { Reason = "review-requested" };
                break;
            case "Assigned":
                _filter = new NotificationFilter { Reason = "assign" };
                break;
            case "Team mentions":
                _filter = new NotificationFilter { Reason = "team-mention" };
                break;
            case "Clear all filters":
                _filter = new NotificationFilter();
                break;
        }

        _selectedIndex = 0;
        _scrollOffset = 0;
        _needsRefresh = true;
        Console.Clear();
        return Task.CompletedTask;
    }

    private void ShowHelp()
    {
        AnsiConsole.Clear();
        AnsiConsole.Write(new Rule("[green]gh-inbox Help[/]") { Justification = Justify.Center });
        AnsiConsole.WriteLine();

        var table = new Table().Border(TableBorder.Rounded);
        table.AddColumn("Key");
        table.AddColumn("Action");

        table.AddRow("j / ↓", "Move down");
        table.AddRow("k / ↑", "Move up");
        table.AddRow("g", "Go to top");
        table.AddRow("G", "Go to bottom");
        table.AddRow("r", "Mark as read");
        table.AddRow("R", "Mark all visible as read");
        table.AddRow("u", "Unsubscribe from thread");
        table.AddRow("o", "Open in browser");
        table.AddRow("p", "Preview details");
        table.AddRow("f", "Filter menu");
        table.AddRow("?", "Show this help");
        table.AddRow("q / Esc", "Quit");

        AnsiConsole.Write(table);
        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine("[grey]Press any key to return...[/]");
        Console.ReadKey(intercept: true);
        Console.Clear();
    }

    private static string GetFilterSummary()
    {
        // Simplified for display
        return "all";
    }

    private static string Truncate(string text, int maxLength)
    {
        if (text.Length <= maxLength) return text;
        return text.Substring(0, maxLength - 3) + "...";
    }

    private static string EscapeMarkup(string? text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        return text.Replace("[", "[[").Replace("]", "]]").Replace("\r", "").Replace("\n", " ");
    }

    private static int ExtractNumber(string? url)
    {
        if (string.IsNullOrEmpty(url)) return 0;
        var parts = url.Split('/');
        if (parts.Length > 0 && int.TryParse(parts[^1], out var num))
            return num;
        return 0;
    }
}
