using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace gh_inbox;

public class GitHubApi
{
    private readonly HttpClient _client;
    private string? _token;

    public GitHubApi()
    {
        _client = new HttpClient
        {
            BaseAddress = new Uri("https://api.github.com/")
        };
        _client.DefaultRequestHeaders.Add("Accept", "application/vnd.github+json");
        _client.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");
        _client.DefaultRequestHeaders.Add("User-Agent", "gh-inbox/1.0");
    }

    public async Task<bool> EnsureAuthenticatedAsync()
    {
        try
        {
            var token = await GetGhTokenAsync();
            if (string.IsNullOrEmpty(token))
            {
                return false;
            }
            _token = token;
            _client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _token);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static async Task<string?> GetGhTokenAsync()
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "gh",
                Arguments = "auth token",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(psi);
            if (process == null) return null;

            var output = await process.StandardOutput.ReadToEndAsync();
            var error = await process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();

            if (process.ExitCode != 0)
            {
                return null;
            }

            return output.Trim();
        }
        catch
        {
            return null;
        }
    }

    public async Task<List<GitHubNotification>> GetNotificationsAsync(NotificationFilter? filter = null)
    {
        var queryParams = new List<string>();

        if (filter?.Unread == true)
        {
            queryParams.Add("all=false");
        }
        else
        {
            queryParams.Add("all=true");
        }

        queryParams.Add("per_page=100");
        queryParams.Add("participating=" + (filter?.Reason == "mention" || filter?.Reason == "review-requested" ? "true" : "false"));

        var url = "notifications" + (queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : "");

        var response = await _client.GetAsync(url);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();
        var notifications = JsonSerializer.Deserialize<List<GitHubNotification>>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        }) ?? new List<GitHubNotification>();

        // Apply client-side filters
        if (filter != null)
        {
            if (!string.IsNullOrEmpty(filter.Repo))
            {
                notifications = notifications
                    .Where(n => n.Repository?.FullName?.Equals(filter.Repo, StringComparison.OrdinalIgnoreCase) == true)
                    .ToList();
            }

            if (!string.IsNullOrEmpty(filter.Type))
            {
                notifications = notifications
                    .Where(n => n.Subject?.Type?.Equals(filter.Type, StringComparison.OrdinalIgnoreCase) == true)
                    .ToList();
            }

            if (!string.IsNullOrEmpty(filter.Reason))
            {
                notifications = notifications
                    .Where(n => n.Reason?.Equals(filter.Reason, StringComparison.OrdinalIgnoreCase) == true)
                    .ToList();
            }
        }

        return notifications;
    }

    public async Task<bool> MarkAsReadAsync(string threadId)
    {
        try
        {
            var response = await _client.PatchAsync($"notifications/threads/{threadId}", new StringContent("", Encoding.UTF8, "application/json"));
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> MarkAllAsReadAsync(string? repo = null)
    {
        try
        {
            var url = "notifications";
            if (!string.IsNullOrEmpty(repo))
            {
                // Get repo ID first
                var repoResponse = await _client.GetAsync($"repos/{repo}");
                if (!repoResponse.IsSuccessStatusCode) return false;

                var repoJson = await repoResponse.Content.ReadAsStringAsync();
                var repoData = JsonSerializer.Deserialize<Repository>(repoJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (repoData == null) return false;

                url = $"repos/{repo}/notifications";
            }

            var response = await _client.PutAsync(url, new StringContent("{\"read\":true}", Encoding.UTF8, "application/json"));
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> UnsubscribeAsync(string threadId)
    {
        try
        {
            var content = new StringContent("{\"ignored\":true}", Encoding.UTF8, "application/json");
            var response = await _client.PutAsync($"notifications/threads/{threadId}/subscription", content);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }
}
