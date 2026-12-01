using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace LagRanger.App.Services;

public sealed class RelayException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>
/// The family relay (a small Cloudflare Worker shared by the Pixel Posse programs). It turns a bug report or a
/// feature request into an issue in a private inbox. Used only when the user clicks Send.
/// </summary>
public static class Relay
{
    private const string BaseUrl = "https://sensei-relay.quiet-lantern-b36d.workers.dev";
    private const string AppName = "lag-ranger";

    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("LagRanger/" + AppInfo.Version);
        client.DefaultRequestHeaders.Add("X-Pixel-Posse", AppName);
        return client;
    }

    public static Task SendBugAsync(string subject, string text) => PostAsync("report", subject, text);

    public static Task SendIdeaAsync(string subject, string text) => PostAsync("idea", subject, text);

    private static async Task PostAsync(string kind, string subject, string text)
    {
        try
        {
            var body = JsonSerializer.Serialize(new { title = subject, text, version = AppInfo.Version });
            using var content = new StringContent(body, Encoding.UTF8, "application/json");
            using var response = await Http.PostAsync($"{BaseUrl}/app/{AppName}/{kind}", content);
            Log.Info("relay", $"{kind}: {(int)response.StatusCode}");
            if (!response.IsSuccessStatusCode) throw new RelayException(response.StatusCode switch
            {
                HttpStatusCode.TooManyRequests => "Too many messages in a short time. Wait a minute and try again.",
                HttpStatusCode.BadRequest => "The text is too short. Write a little more and try again.",
                _ => "The mailbox did not take the message. Try again later.",
            });
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new RelayException("Lag Ranger could not reach the mailbox. Check your internet connection and try again.", ex);
        }
    }
}
