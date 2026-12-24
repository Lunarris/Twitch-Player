using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace TwitchAudio;

public sealed class PlaybackException(string message) : Exception(message);

internal sealed partial class TwitchStream : IDisposable
{
    private const string ClientId = "kimne78kx3ncx6brgo4mv6wki5h1ko";
    private const int TokenAttempts = 4;
    private const int TokenRetryDelayMs = 300;
    private const string TokenQuery =
        "query($login: String!) { streamPlaybackAccessToken(channelName: $login, params: "
        + "{platform: \"web\", playerBackend: \"mediaplayer\", playerType: \"site\"}) { value signature } }";

    private readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(15) };

    [GeneratedRegex(@"\A[a-z0-9_]{1,25}\z")]
    private static partial Regex ChannelPattern();

    public static bool IsChannelName(string login) => ChannelPattern().IsMatch(login);

    public static string NormalizeChannel(string channel)
    {
        var login = channel.Trim().ToLowerInvariant();
        if (!IsChannelName(login))
            throw new PlaybackException($"\"{channel}\" isn't a valid Twitch channel name.");

        return login;
    }

    public async Task<string> GetAudioUrlAsync(string login)
    {
        var access = await GetAccessTokenAsync(login).ConfigureAwait(false);
        if (access.ValueKind == JsonValueKind.Null)
            throw new PlaybackException($"There is no Twitch channel called {login}.");

        var token = Uri.EscapeDataString(access.GetProperty("value").GetString()!);
        var signature = Uri.EscapeDataString(access.GetProperty("signature").GetString()!);
        var playlistUrl = $"https://usher.ttvnw.net/api/channel/hls/{login}.m3u8"
            + $"?allow_source=true&allow_audio_only=true&player=twitchweb&platform=web&sig={signature}&token={token}";

        using var playlist = await http.GetAsync(playlistUrl).ConfigureAwait(false);
        if (playlist.StatusCode == HttpStatusCode.NotFound)
            throw new PlaybackException($"{login} isn't live right now.");

        playlist.EnsureSuccessStatusCode();
        return PickAudioUrl(await playlist.Content.ReadAsStringAsync().ConfigureAwait(false));
    }

    private async Task<JsonElement> GetAccessTokenAsync(string login)
    {
        for (var attempt = 1; ; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "https://gql.twitch.tv/gql");
            request.Headers.Add("Client-ID", ClientId);
            request.Content = JsonContent.Create(new { query = TokenQuery, variables = new { login } });

            using var response = await http.SendAsync(request).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();

            if (TryReadAccessToken(await response.Content.ReadAsStringAsync().ConfigureAwait(false), out var access))
                return access;

            if (attempt == TokenAttempts)
                throw new PlaybackException($"Twitch didn't return a stream for {login}. Try again in a moment.");

            await Task.Delay(TokenRetryDelayMs * attempt).ConfigureAwait(false);
        }
    }

    internal static bool TryReadAccessToken(string body, out JsonElement access)
    {
        access = default;
        using var json = JsonDocument.Parse(body);
        if (json.RootElement.ValueKind != JsonValueKind.Object
            || !json.RootElement.TryGetProperty("data", out var data)
            || data.ValueKind != JsonValueKind.Object
            || !data.TryGetProperty("streamPlaybackAccessToken", out var token))
            return false;

        if (token.ValueKind == JsonValueKind.Null && json.RootElement.TryGetProperty("errors", out _))
            return false;

        access = token.Clone();
        return true;
    }

    internal static string PickAudioUrl(string playlist)
    {
        string? fallback = null;
        var fallbackBandwidth = long.MaxValue;
        string? info = null;

        foreach (var raw in playlist.Split('\n'))
        {
            var line = raw.Trim();
            if (line.StartsWith("#EXT-X-STREAM-INF:", StringComparison.Ordinal))
            {
                info = line;
                continue;
            }

            if (info == null || line.Length == 0 || line[0] == '#')
                continue;

            if (info.Contains("VIDEO=\"audio_only\"", StringComparison.Ordinal))
                return line;

            var match = BandwidthPattern().Match(info);
            var bandwidth = match.Success ? long.Parse(match.Groups[1].ValueSpan) : long.MaxValue - 1;
            if (bandwidth < fallbackBandwidth)
            {
                fallback = line;
                fallbackBandwidth = bandwidth;
            }

            info = null;
        }

        return fallback ?? throw new InvalidOperationException("Twitch returned a playlist with no streams");
    }

    [GeneratedRegex("[:,]BANDWIDTH=([0-9]{1,18})")]
    private static partial Regex BandwidthPattern();

    public void Dispose() => http.Dispose();
}
