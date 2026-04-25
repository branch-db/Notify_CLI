using System.ComponentModel;
using Spectre.Console;
using Spectre.Console.Cli;

namespace gh_inbox.Commands;

[Description("List notifications in plain text (for scripting)")]
public class ListCommand : AsyncCommand<ListCommand.Settings>
{
    public class Settings : CommandSettings
    {
        [CommandOption("--unread")]
        [Description("Show only unread notifications")]
        public bool Unread { get; set; }

        [CommandOption("--repo")]
        [Description("Filter by repository (owner/repo)")]
        public string? Repo { get; set; }

        [CommandOption("--type")]
        [Description("Filter by type (PullRequest, Issue, Release, Commit, Discussion)")]
        public string? Type { get; set; }

        [CommandOption("--reason")]
        [Description("Filter by reason (assign, author, comment, mention, review-requested, team-mention, etc.)")]
        public string? Reason { get; set; }

        [CommandOption("--json")]
        [Description("Output as JSON")]
        public bool Json { get; set; }

        [CommandOption("--limit")]
        [Description("Limit the number of notifications")]
        public int? Limit { get; set; }
    }

    public override async Task<int> ExecuteAsync(CommandContext context, Settings settings)
    {
        var api = new GitHubApi();
        if (!await api.EnsureAuthenticatedAsync())
        {
            AnsiConsole.MarkupLine("[red]Error: Not authenticated with GitHub CLI.[/]");
            AnsiConsole.MarkupLine("Run [yellow]gh auth login[/] first.");
            return 1;
        }

        var filter = new NotificationFilter
        {
            Unread = settings.Unread ? true : null,
            Repo = settings.Repo,
            Type = settings.Type,
            Reason = settings.Reason
        };

        List<GitHubNotification> notifications;
        try
        {
            notifications = await api.GetNotificationsAsync(filter);
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[red]Error fetching notifications: {EscapeMarkup(ex.Message)}[/]");
            return 1;
        }

        if (settings.Limit.HasValue)
        {
            notifications = notifications.Take(settings.Limit.Value).ToList();
        }

        if (settings.Json)
        {
            OutputJson(notifications);
        }
        else
        {
            OutputTable(notifications);
        }

        return 0;
    }

    private static void OutputTable(List<GitHubNotification> notifications)
    {
        if (notifications.Count == 0)
        {
            AnsiConsole.MarkupLine("[grey]No notifications found.[/]");
            return;
        }

        var table = new Table().Border(TableBorder.Rounded);
        table.AddColumn("Status");
        table.AddColumn("Repo");
        table.AddColumn("Type");
        table.AddColumn("Title");
        table.AddColumn("Reason");
        table.AddColumn("Updated");

        foreach (var n in notifications)
        {
            var status = n.Unread ? "[bold]●[/]" : " ";
            var repo = EscapeMarkup(n.Repository?.FullName ?? "unknown");
            var type = n.SubjectType;
            var title = EscapeMarkup(Truncate(n.Subject?.Title ?? "(no title)", 60));
            var reason = n.Reason;
            var updated = n.TimeAgo;

            table.AddRow(status, repo, type, title, reason, updated);
        }

        AnsiConsole.Write(table);
        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine($"[grey]Total: {notifications.Count} notifications[/]");
    }

    private static void OutputJson(List<GitHubNotification> notifications)
    {
        var items = notifications.Select(n => new
        {
            n.Id,
            n.Unread,
            n.Reason,
            n.UpdatedAt,
            Subject = new
            {
                n.Subject?.Title,
                n.Subject?.Type,
                n.Subject?.Url
            },
            Repository = n.Repository?.FullName,
            n.HtmlUrl
        });

        Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(items, new System.Text.Json.JsonSerializerOptions
        {
            WriteIndented = true
        }));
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
}
