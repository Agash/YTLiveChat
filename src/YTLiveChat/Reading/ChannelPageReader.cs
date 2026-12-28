using YTLiveChat.Wire;

namespace YTLiveChat.Reading;

/// <summary>Reads a channel's page in English.</summary>
internal static class ChannelPageReader
{
    /// <summary>The channel's profile; null when the page has none.</summary>
    /// <exception cref="LiveChatException">The page has no data.</exception>
    public static ChannelInfo? Read(ReadOnlySpan<byte> page)
    {
        ChannelPageData data = PageContent.InitialData(page, WireJson.Default.ChannelPageData);
        if (data.Metadata?.ChannelMetadataRenderer is not { ExternalId: { } id } channel)
        {
            return null;
        }

        PageHeaderViewModel? header = data.Header?.PageHeaderRenderer?.Content?.PageHeaderViewModel;
        ChannelInfo info = new()
        {
            ChannelId = id,
            Handle = Texts.HandleIn(channel.VanityChannelUrl),
            Title = channel.Title ?? string.Empty,
            Description = channel.Description,
            Keywords = channel.Keywords,
            AvatarUrl =
                header?.Image?.DecoratedAvatarViewModel?.Avatar?.AvatarViewModel?.Image.ToUrl(),
            BannerUrl = header?.Banner?.ImageBannerViewModel?.Image.ToUrl(),
            IsVerified = HasMark(header, "CHECK_CIRCLE_FILLED"),
            IsOfficialArtist = HasMark(header, "AUDIO_BADGE"),
            // The button to join names it, at a place that depends on the page's layout.
            HasMemberships = page.IndexOf("sponsorshipsPurchaseContext"u8) >= 0,
            Link = header?.Attribution?.AttributionViewModel?.Text?.Content,
        };
        foreach ((string text, string? label) in PartsOf(header?.Metadata))
        {
            info = Add(info, text, label);
        }

        return info;
    }

    /// <summary>The texts under a title, one after another.</summary>
    public static IEnumerable<string> Parts(ContentMetadata? metadata) =>
        PartsOf(metadata).Select(static part => part.Text);

    private static IEnumerable<(string Text, string? Label)> PartsOf(ContentMetadata? metadata)
    {
        foreach (MetadataRow row in metadata?.ContentMetadataViewModel?.MetadataRows ?? [])
        {
            foreach (MetadataPart part in row.MetadataParts ?? [])
            {
                if (part.Text?.Content is { Length: > 0 } text)
                {
                    yield return (text, part.AccessibilityLabel);
                }
            }
        }
    }

    // "@handle", "1.16M subscribers", "1,259 videos"; or since December 2026 "@handle" and one text for both counts with
    // icons between them, "1.25M1.4K", whose label has the words: "1.25 million subscribers, 1.4K videos".
    private static ChannelInfo Add(ChannelInfo info, string text, string? label)
    {
        if (Texts.ToHandle(text) is { } handle)
        {
            return info with { Handle = info.Handle ?? handle };
        }

        string words = text.Contains(' ', StringComparison.Ordinal) ? text : label ?? text;
        foreach (string count in words.Split([", "], StringSplitOptions.None))
        {
            info = count.Split(' ')[^1] switch
            {
                "subscribers" or "subscriber" => info with
                {
                    SubscriberCountText = count,
                    SubscriberCount = Numbers.EnglishCount(count),
                },
                "videos" or "video" => info with { VideoCount = Numbers.EnglishCount(count) },
                _ => info,
            };
        }

        return info;
    }

    private static bool HasMark(PageHeaderViewModel? header, string name) =>
        header?.Title?.DynamicTextViewModel?.Text?.AttachmentRuns?.Any(run =>
            run.Element?.Type?.ImageType?.Image?.Sources?.Any(source =>
                source.ClientResource?.ImageName == name
            ) == true
        ) == true;
}
