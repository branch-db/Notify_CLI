using System.ComponentModel;
using Spectre.Console;
using Spectre.Console.Cli;

namespace gh_inbox.Commands;

[Description("Unsubscribe from a notification thread")]
public class UnsubscribeCommand : AsyncCommand<UnsubscribeCommand.Settings>
{
    public class Settings : CommandSettings
    {
        [CommandArgument(0, "<thread-id>")]
        [Description("Notification thread ID to unsubscribe from")]
        public string ThreadId { get; set; } = string.Empty;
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

        if (string.IsNullOrEmpty(settings.ThreadId))
        {
            AnsiConsole.MarkupLine("[red]Error: No thread ID provided.[/]");
            AnsiConsole.MarkupLine("Usage: gh-inbox unsubscribe <thread-id>");
            return 1;
        }

        var success = await api.UnsubscribeAsync(settings.ThreadId);
        if (success)
        {
            AnsiConsole.MarkupLine("[green]Unsubscribed from thread.[/]");
            return 0;
        }
        else
        {
            AnsiConsole.MarkupLine("[red]Failed to unsubscribe from thread.[/]");
            return 1;
        }
    }
}
