using System.ComponentModel;
using Spectre.Console;
using Spectre.Console.Cli;

namespace gh_inbox.Commands;

[Description("Mark notifications as read")]
public class ReadCommand : AsyncCommand<ReadCommand.Settings>
{
    public class Settings : CommandSettings
    {
        [CommandArgument(0, "[thread-id]")]
        [Description("Notification thread ID to mark as read")]
        public string? ThreadId { get; set; }

        [CommandOption("--repo")]
        [Description("Mark all notifications in a repository as read (owner/repo)")]
        public string? Repo { get; set; }

        [CommandOption("--all")]
        [Description("Mark all notifications as read")]
        public bool All { get; set; }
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

        if (settings.All)
        {
            if (!AnsiConsole.Confirm("Mark [bold]all[/] notifications as read?"))
            {
                AnsiConsole.MarkupLine("[grey]Cancelled.[/]");
                return 0;
            }

            var success = await api.MarkAllAsReadAsync();
            if (success)
            {
                AnsiConsole.MarkupLine("[green]All notifications marked as read.[/]");
                return 0;
            }
            else
            {
                AnsiConsole.MarkupLine("[red]Failed to mark notifications as read.[/]");
                return 1;
            }
        }

        if (!string.IsNullOrEmpty(settings.Repo))
        {
            if (!AnsiConsole.Confirm($"Mark all notifications in [bold]{EscapeMarkup(settings.Repo)}[/] as read?"))
            {
                AnsiConsole.MarkupLine("[grey]Cancelled.[/]");
                return 0;
            }

            var success = await api.MarkAllAsReadAsync(settings.Repo);
            if (success)
            {
                AnsiConsole.MarkupLine($"[green]All notifications in {EscapeMarkup(settings.Repo)} marked as read.[/]");
                return 0;
            }
            else
            {
                AnsiConsole.MarkupLine("[red]Failed to mark notifications as read.[/]");
                return 1;
            }
        }

        if (string.IsNullOrEmpty(settings.ThreadId))
        {
            AnsiConsole.MarkupLine("[red]Error: No thread ID provided.[/]");
            AnsiConsole.MarkupLine("Usage: gh-inbox read <thread-id>");
            AnsiConsole.MarkupLine("       gh-inbox read --repo owner/repo");
            AnsiConsole.MarkupLine("       gh-inbox read --all");
            return 1;
        }

        var singleSuccess = await api.MarkAsReadAsync(settings.ThreadId);
        if (singleSuccess)
        {
            AnsiConsole.MarkupLine("[green]Notification marked as read.[/]");
            return 0;
        }
        else
        {
            AnsiConsole.MarkupLine("[red]Failed to mark notification as read.[/]");
            return 1;
        }
    }

    private static string EscapeMarkup(string? text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        return text.Replace("[", "[[").Replace("]", "]]").Replace("\r", "").Replace("\n", " ");
    }
}
