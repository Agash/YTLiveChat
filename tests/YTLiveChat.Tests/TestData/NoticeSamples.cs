namespace YTLiveChat.Tests.TestData;

/// <summary>YouTube's notices in the chat.</summary>
internal static class NoticeSamples
{
    /// <summary>Only subscribers of five minutes can write.</summary>
    public const string SubscribersOnly = """
        {
          "addChatItemAction": {
            "item": {
              "liveChatViewerEngagementMessageRenderer": {
                "id": "token-1",
                "timestampUsec": "1775908564579677",
                "icon": {"iconType": "YOUTUBE_ROUND"},
                "message": {
                  "runs": [
                    {
                      "text": "Subscribers-only mode. Messages that appear are from people who’ve subscribed to this channel for "
                    },
                    {"text": "5 minutes"},
                    {"text": " or longer."}
                  ]
                },
                "actionButton": {
                  "buttonRenderer": {
                    "style": "STYLE_BLUE_TEXT",
                    "text": {"simpleText": "Learn more"},
                    "navigationEndpoint": {
                      "commandMetadata": {
                        "webCommandMetadata": {"url": "//support.google.com/youtube/?p=subs_only_chat_viewer&hl=en"}
                      },
                      "urlEndpoint": {"url": "//support.google.com/youtube/?p=subs_only_chat_viewer&hl=en"}
                    },
                    "accessibilityData": {"accessibilityData": {"label": "Learn more"}}
                  }
                }
              }
            }
          }
        }
        """;

    /// <summary>Only subscribers of twenty minutes can write.</summary>
    public const string SubscribersOnlyFor20Minutes = """
        {
          "addChatItemAction": {
            "item": {
              "liveChatViewerEngagementMessageRenderer": {
                "id": "token-2",
                "timestampUsec": "1775908564553221",
                "icon": {"iconType": "YOUTUBE_ROUND"},
                "message": {
                  "runs": [
                    {
                      "text": "Subscribers-only mode. Messages that appear are from people who’ve subscribed to this channel for "
                    },
                    {"text": "20 minutes"},
                    {"text": " or longer."}
                  ]
                },
                "actionButton": {
                  "buttonRenderer": {
                    "style": "STYLE_BLUE_TEXT",
                    "text": {"simpleText": "Learn more"},
                    "navigationEndpoint": {
                      "commandMetadata": {
                        "webCommandMetadata": {"url": "//support.google.com/youtube/?p=subs_only_chat_viewer&hl=en"}
                      },
                      "urlEndpoint": {"url": "//support.google.com/youtube/?p=subs_only_chat_viewer&hl=en"}
                    },
                    "accessibilityData": {"accessibilityData": {"label": "Learn more"}}
                  }
                }
              }
            }
          }
        }
        """;

    /// <summary>The welcome with the guidelines.</summary>
    public const string Guidelines = """
        {
          "addChatItemAction": {
            "item": {
              "liveChatViewerEngagementMessageRenderer": {
                "id": "token-3",
                "timestampUsec": "1775908564612021",
                "icon": {"iconType": "YOUTUBE_ROUND"},
                "message": {
                  "runs": [
                    {
                      "text": "Welcome to live chat! Remember to guard your privacy and abide by our community guidelines."
                    }
                  ]
                },
                "actionButton": {
                  "buttonRenderer": {
                    "style": "STYLE_BLUE_TEXT",
                    "text": {"simpleText": "Learn more"},
                    "navigationEndpoint": {
                      "commandMetadata": {
                        "webCommandMetadata": {"url": "//support.google.com/youtube/answer/2853856?hl=en#safe"}
                      },
                      "urlEndpoint": {"url": "//support.google.com/youtube/answer/2853856?hl=en#safe"}
                    },
                    "accessibilityData": {"accessibilityData": {"label": "Learn more"}}
                  }
                }
              }
            }
          }
        }
        """;

    /// <summary>The result of a poll, without a time and a button.</summary>
    public const string PollResult = """
        {
          "addChatItemAction": {
            "item": {
              "liveChatViewerEngagementMessageRenderer": {
                "id": "token-4",
                "icon": {"iconType": "POLL"},
                "message": {
                  "runs": [
                    {"text": "A (70%)"},
                    {"text": "\n"},
                    {"text": "B (30%)"},
                    {"text": "\n"},
                    {"text": "\n"},
                    {"text": "Poll complete: 1.3K votes"}
                  ]
                }
              }
            }
          }
        }
        """;

    /// <summary>The result of a poll with its question.</summary>
    public const string PollResultWithQuestion = """
        {
          "addChatItemAction": {
            "item": {
              "liveChatViewerEngagementMessageRenderer": {
                "id": "token-15",
                "icon": {"iconType": "POLL"},
                "message": {
                  "runs": [
                    {"text": "A or B?", "bold": true},
                    {"text": "\n"},
                    {"text": "B (53%)"},
                    {"text": "\n"},
                    {"text": "A (47%)"},
                    {"text": "\n"},
                    {"text": "\n"},
                    {"text": "Poll complete: 1.9K votes"}
                  ]
                }
              }
            }
          }
        }
        """;

    /// <summary>The chat's mode changed.</summary>
    public const string ModeChange = """
        {
          "addChatItemAction": {
            "item": {
              "liveChatModeChangeMessageRenderer": {
                "id": "MODE_CHANGE_TEST_01",
                "timestampUsec": "1776033641718643",
                "icon": {"iconType": "QUESTION_ANSWER"},
                "text": {
                  "runs": [
                    {"text": "@channel6", "bold": true},
                    {"text": " turned off subscribers-only mode", "bold": true}
                  ]
                },
                "subtext": {"runs": [{"text": "Anyone can send a message", "italics": true}]}
              }
            }
          }
        }
        """;
}
