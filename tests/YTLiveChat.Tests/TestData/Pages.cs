using System.Globalization;
using System.Text;

namespace YTLiveChat.Tests.TestData;

/// <summary>Pages and answers in YouTube's shapes, reduced to what the library reads.</summary>
internal static class Pages
{
    public const string NoStream =
        """<script>var ytInitialData = {"header":{"pageHeaderRenderer":{}}};</script>""";

    /// <summary>A watch page with a chat.</summary>
    public static string Watch(
        string videoId,
        string continuation = "start",
        bool isLive = true
    ) => $$$$$$"""
        <!DOCTYPE html><html><head><script>ytcfg.set({"INNERTUBE_API_KEY":"key","INNERTUBE_CONTEXT_CLIENT_VERSION":"2.0"});
        </script></head><body><script>var ytInitialPlayerResponse = {"playabilityStatus":{"status":"OK"},
        "videoDetails":{"videoId":"{{{{{{videoId}}}}}}"},"microformat":{"playerMicroformatRenderer":{
        "liveBroadcastDetails":{"isLiveNow":{{{{{{(isLive ? "true" : "false")}}}}}} } }}};</script>
        <script>var ytInitialData = {"currentVideoEndpoint":{"watchEndpoint":{"videoId":"{{{{{{videoId}}}}}}"}},
        "contents":{"twoColumnWatchNextResults":{"results":{"results":{"contents":[{"videoSecondaryInfoRenderer":{
        "owner":{"videoOwnerRenderer":{"navigationEndpoint":{"browseEndpoint":{"browseId":"UCchannel"}}}} }}]}},
        "conversationBar":{"liveChatRenderer":{"continuations":[{"reloadContinuationData":{
        "continuation":"{{{{{{continuation}}}}}}"}}]}}}}};</script></body></html>
        """;

    /// <summary>A streams tab with streams in the given states, in their order.</summary>
    public static string Streams(params (string VideoId, StreamStatus Status)[] streams)
    {
        StringBuilder entries = new();
        foreach ((string videoId, StreamStatus status) in streams)
        {
            string badge = status switch
            {
                StreamStatus.Live =>
                    """{"text":"LIVE","badgeStyle":"THUMBNAIL_OVERLAY_BADGE_STYLE_LIVE"}""",
                StreamStatus.Upcoming =>
                    """{"text":"Upcoming","badgeStyle":"THUMBNAIL_OVERLAY_BADGE_STYLE_DEFAULT"}""",
                _ => """{"text":"1:02:03","badgeStyle":"THUMBNAIL_OVERLAY_BADGE_STYLE_DEFAULT"}""",
            };
            _ = entries
                .Append(entries.Length == 0 ? string.Empty : ",")
                .Append(
                    CultureInfo.InvariantCulture,
                    $$$$"""
                    {"richItemRenderer":{"content":{"lockupViewModel":{"contentId":"{{{{videoId}}}}",
                    "contentType":"LOCKUP_CONTENT_TYPE_VIDEO","contentImage":{"thumbnailViewModel":{"overlays":[
                    {"thumbnailBottomOverlayViewModel":{"badges":[{"thumbnailBadgeViewModel":{{{{badge}}}} }]}}]}} }} }}
                    """
                );
        }

        return $$"""<script>var ytInitialData = {"contents":[{{entries}}]};</script>""";
    }

    /// <summary>An answer with changes of the chat; without a token for the next one the chat is closed.</summary>
    public static string Chat(string? next, params string[] actions) =>
        $$"""
        {"continuationContents":{"liveChatContinuation":{
        {{(next is null ? "" : $$$$"""
        "continuations":[{"invalidationContinuationData":{"timeoutMs":10000,"continuation":"{{{{next}}}}"}}],
        """)}}
        "actions":[{{string.Join(',', actions)}}]} } }
        """;

    /// <summary>A first answer, whose header has the choice between the chat's views.</summary>
    public static string ChatWithViews(string? next, params string[] actions) =>
        Chat(next, actions)
            .Replace(
                "\"actions\"",
                """
                "header":{"liveChatHeaderRenderer":{"viewSelector":{"sortFilterSubMenuRenderer":{"subMenuItems":[
                {"title":"Top chat","selected":true,"continuation":{"reloadContinuationData":{"continuation":"top"}}},
                {"title":"Live chat","selected":false,"continuation":{"reloadContinuationData":{"continuation":"all"}}}
                ]}}}},"actions"
                """,
                StringComparison.Ordinal
            );
}
