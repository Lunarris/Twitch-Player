using System;
using System.Collections.Generic;

namespace TwitchAudio;

internal static class TwitchLink
{
    private static readonly HashSet<string> Hosts = ["twitch.tv", "www.twitch.tv", "m.twitch.tv"];

    private static readonly HashSet<string> SitePages =
    [
        "directory", "downloads", "drops", "friends", "inventory", "jobs", "login", "p", "prime", "search",
        "settings", "signup", "store", "subscriptions", "turbo", "videos", "wallet",
    ];

    public static bool TryGetChannel(Uri uri, out string channel)
    {
        channel = "";
        if (!uri.IsAbsoluteUri
            || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)
            || !uri.IsDefaultPort
            || uri.UserInfo.Length > 0
            || !Hosts.Contains(uri.Host))
            return false;

        var name = uri.AbsolutePath.TrimEnd('.', ',', '!', ';', ':', ')', ']', '\'', '"').Trim('/').ToLowerInvariant();
        if (!TwitchStream.IsChannelName(name) || SitePages.Contains(name))
            return false;

        channel = name;
        return true;
    }
}
