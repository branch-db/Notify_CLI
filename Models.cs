using System.Text.Json.Serialization;

namespace gh_inbox;

public class GitHubNotification
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("unread")]
    public bool Unread { get; set; }

    [JsonPropertyName("reason")]
    public string Reason { get; set; } = string.Empty;

    [JsonPropertyName("updated_at")]
    public DateTime UpdatedAt { get; set; }

    [JsonPropertyName("last_read_at")]
    public DateTime? LastReadAt { get; set; }

    [JsonPropertyName("subject")]
    public Subject Subject { get; set; } = new();

    [JsonPropertyName("repository")]
    public Repository Repository { get; set; } = new();

    [JsonPropertyName("url")]
    public string Url { get; set; } = string.Empty;

    [JsonPropertyName("subscription_url")]
    public string SubscriptionUrl { get; set; } = string.Empty;

    public string ReasonEmoji => Reason.ToLowerInvariant() switch
    {
        "assign" => "\ud83d\udcdd",
        "author" => "\u270d\ufe0f",
        "comment" => "\ud83d\udcac",
        "invitation" => "\ud83d\udce9",
        "manual" => "\ud83d\udc46",
        "mention" => "\ud83d\udcac",
        "review-requested" => "\ud83d\udc40",
        "security-alert" => "\ud83d\udea8",
        "state-change" => "\ud83d\udd04",
        "subscribed" => "\ud83d\udd14",
        "team-mention" => "\ud83d\udc65",
        "ci-activity" => "\ud83d\ude80",
        _ => "\ud83d\udd14"
    };

    public string TypeEmoji => Subject?.Type?.ToLowerInvariant() switch
    {
        "pullrequest" => "\ud83d\udd04",
        "issue" => "\ud83d\udcdd",
        "release" => "\ud83c\udf89",
        "commit" => "\ud83d\udc1f",
        "discussion" => "\ud83d\udcac",
        _ => "\ud83d\udce6"
    };

    public string SubjectType => Subject?.Type switch
    {
        "PullRequest" => "PR",
        "Issue" => "Issue",
        "Release" => "Release",
        "Commit" => "Commit",
        "Discussion" => "Discussion",
        _ => "?"
    };

    public string HtmlUrl
    {
        get
        {
            // Convert API URL to HTML URL
            // e.g., https://api.github.com/repos/owner/repo/issues/123 -> https://github.com/owner/repo/issues/123
            if (string.IsNullOrEmpty(Subject?.Url)) return string.Empty;
            return Subject.Url.Replace("https://api.github.com/repos/", "https://github.com/");
        }
    }

    public string TimeAgo
    {
        get
        {
            var diff = DateTime.UtcNow - UpdatedAt;
            if (diff.TotalMinutes < 1) return "just now";
            if (diff.TotalMinutes < 60) return $"{(int)diff.TotalMinutes}m ago";
            if (diff.TotalHours < 24) return $"{(int)diff.TotalHours}h ago";
            if (diff.TotalDays < 7) return $"{(int)diff.TotalDays}d ago";
            return $"{(int)(diff.TotalDays / 7)}w ago";
        }
    }
}

public class Subject
{
    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("url")]
    public string Url { get; set; } = string.Empty;

    [JsonPropertyName("latest_comment_url")]
    public string? LatestCommentUrl { get; set; }

    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;
}

public class Repository
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("full_name")]
    public string FullName { get; set; } = string.Empty;

    [JsonPropertyName("html_url")]
    public string HtmlUrl { get; set; } = string.Empty;

    [JsonPropertyName("owner")]
    public User Owner { get; set; } = new();
}

public class User
{
    [JsonPropertyName("login")]
    public string Login { get; set; } = string.Empty;

    [JsonPropertyName("avatar_url")]
    public string AvatarUrl { get; set; } = string.Empty;
}

public class Subscription
{
    [JsonPropertyName("subscribed")]
    public bool IsSubscribed { get; set; }

    [JsonPropertyName("ignored")]
    public bool IsIgnored { get; set; }

    [JsonPropertyName("reason")]
    public string? Reason { get; set; }
}

public class NotificationFilter
{
    public bool? Unread { get; set; }
    public string? Repo { get; set; }
    public string? Type { get; set; }
    public string? Reason { get; set; }
    public bool GroupByRepo { get; set; }
}
