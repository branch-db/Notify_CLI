using gh_inbox.Commands;
using Spectre.Console;
using Spectre.Console.Cli;

namespace gh_inbox;

public class Program
{
    public static async Task<int> Main(string[] args)
    {
        var app = new CommandApp();

        app.Configure(config =>
        {
            config.SetApplicationName("gh-inbox");
            config.SetApplicationVersion("1.0.0");

            config.AddCommand<ListCommand>("list")
                .WithDescription("List notifications in plain text (for scripting)")
                .WithExample("list")
                .WithExample("list", "--unread")
                .WithExample("list", "--repo", "cli/cli")
                .WithExample("list", "--reason", "review-requested")
                .WithExample("list", "--json");

            config.AddCommand<ReadCommand>("read")
                .WithDescription("Mark notifications as read")
                .WithExample("read", "123456789")
                .WithExample("read", "--repo", "cli/cli")
                .WithExample("read", "--all");

            config.AddCommand<UnsubscribeCommand>("unsubscribe")
                .WithDescription("Unsubscribe from a notification thread")
                .WithExample("unsubscribe", "123456789");
        });

        // If no args, launch the TUI
        if (args.Length == 0)
        {
            var tui = new InboxTui();
            await tui.RunAsync();
            return 0;
        }

        return await app.RunAsync(args);
    }
}
