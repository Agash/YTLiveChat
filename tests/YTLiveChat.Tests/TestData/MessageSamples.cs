namespace YTLiveChat.Tests.TestData;

/// <summary>Messages and what happens to them.</summary>
internal static class MessageSamples
{
    /// <summary>A message with an emoji of Unicode.</summary>
    public const string WithStandardEmoji = """
        {
          "message": {
            "runs": [
              {"text": "Congratulations "},
              {
                "emoji": {
                  "emojiId": "🥳",
                  "shortcuts": [":partying_face:"],
                  "searchTerms": ["partying", "face"],
                  "image": {
                    "thumbnails": [{"url": "https://fonts.gstatic.com/s/e/notoemoji/15.1/1f973/72.png"}],
                    "accessibility": {"accessibilityData": {"label": "🥳 Partying Face"}}
                  },
                  "isCustomEmoji": false
                }
              }
            ]
          },
          "id": "MSG_ID_STD_EMOJI_01",
          "timestampUsec": "1776033641718643",
          "authorName": {"simpleText": "EmojiFan"},
          "authorPhoto": {"thumbnails": [{"url": "https://yt3.ggpht.com/image60"}]},
          "authorExternalChannelId": "UC_CHANNEL_ID_EF"
        }
        """;

    /// <summary>A message with an emoji of the channel.</summary>
    public const string WithChannelEmoji = """
        {
          "message": {
            "runs": [
              {"text": "Check this out: "},
              {
                "emoji": {
                  "emojiId": "CUSTOM_EMOJI_ID_CAT",
                  "shortcuts": [":customcat:"],
                  "searchTerms": ["customcat_emote"],
                  "image": {
                    "thumbnails": [{"url": "https://yt3.ggpht.com/image61"}],
                    "accessibility": {"accessibilityData": {"label": ":customcat:"}}
                  },
                  "isCustomEmoji": true
                }
              }
            ]
          },
          "id": "MSG_ID_CUSTOM_EMOJI_01",
          "timestampUsec": "1776033641718643",
          "authorName": {"simpleText": "ChannelSupporter"},
          "authorPhoto": {"thumbnails": [{"url": "https://yt3.ggpht.com/image62"}]},
          "authorExternalChannelId": "UC_CHANNEL_ID_CS"
        }
        """;

    /// <summary>A message of words and emoji.</summary>
    public const string Mixed = """
        {
          "message": {
            "runs": [
              {"text": "Text part 1, "},
              {
                "emoji": {
                  "emojiId": "👍",
                  "shortcuts": [":thumbs_up:"],
                  "searchTerms": ["thumbs", "up"],
                  "image": {
                    "thumbnails": [{"url": "https://fonts.gstatic.com/s/e/notoemoji/15.1/1f44d/72.png"}],
                    "accessibility": {"accessibilityData": {"label": "👍 Thumbs Up"}}
                  },
                  "isCustomEmoji": false
                }
              },
              {"text": " then more text."}
            ]
          },
          "id": "MSG_ID_MIXED_01",
          "timestampUsec": "1776033641718643",
          "authorName": {"simpleText": "MixedUser"},
          "authorPhoto": {"thumbnails": [{"url": "https://yt3.ggpht.com/image63"}]},
          "authorExternalChannelId": "UC_CHANNEL_ID_MU"
        }
        """;

    /// <summary>A message of the third in the channel's ranking.</summary>
    public const string WithRank = """
        {
          "addChatItemAction": {
            "item": {
              "liveChatTextMessageRenderer": {
                "message": {"runs": [{"text": "a message"}]},
                "authorName": {"simpleText": "@viewer2"},
                "authorPhoto": {
                  "thumbnails": [
                    {"url": "https://yt3.ggpht.com/image7", "width": 32},
                    {"url": "https://yt3.ggpht.com/image7", "width": 64}
                  ]
                },
                "id": "token-12",
                "timestampUsec": "1776006931294583",
                "authorBadges": [
                  {
                    "liveChatAuthorBadgeRenderer": {
                      "customThumbnail": {
                        "thumbnails": [
                          {"url": "https://yt3.ggpht.com/image8", "width": 16},
                          {"url": "https://yt3.ggpht.com/image8", "width": 32}
                        ]
                      },
                      "tooltip": "Member (2 years)",
                      "accessibility": {"accessibilityData": {"label": "Member (2 years)"}}
                    }
                  }
                ],
                "authorExternalChannelId": "UCchannel000000000000002",
                "beforeContentButtons": [
                  {
                    "buttonViewModel": {
                      "title": "#3",
                      "style": "BUTTON_VIEW_MODEL_STYLE_CUSTOM",
                      "type": "BUTTON_VIEW_MODEL_TYPE_FILLED"
                    }
                  }
                ]
              }
            }
          }
        }
        """;

    /// <summary>A message is removed.</summary>
    public const string Removed = """
        {"removeChatItemAction": {"targetItemId": "REMOVED_MSG_ID_01"}}
        """;

    /// <summary>An action without contents.</summary>
    public const string ModerationState = """
        {}
        """;

    /// <summary>The place of a message that is not shown yet.</summary>
    public const string Placeholder = """
        {}
        """;
}
