namespace YTLiveChat.Tests.TestData;

/// <summary>What is shown above the chat.</summary>
internal static class BannerSamples
{
    /// <summary>A pinned message.</summary>
    public const string Pinned = """
        {
          "addBannerToLiveChatCommand": {
            "bannerRenderer": {
              "liveChatBannerRenderer": {
                "header": {
                  "liveChatBannerHeaderRenderer": {
                    "icon": {"iconType": "KEEP"},
                    "text": {"runs": [{"text": "Pinned by "}, {"text": "@channel6"}]}
                  }
                },
                "contents": {
                  "liveChatTextMessageRenderer": {
                    "message": {"runs": [{"text": "Pinned message body"}]},
                    "id": "PINNED_TEXT_ID_01",
                    "timestampUsec": "1776004576422639",
                    "authorName": {"simpleText": "@channel6"},
                    "authorExternalChannelId": "UC_HOST_01",
                    "authorPhoto": {
                      "thumbnails": [
                        {"url": "https://yt3.ggpht.com/image1", "width": 32},
                        {"url": "https://yt3.ggpht.com/image1", "width": 64}
                      ]
                    },
                    "authorBadges": [
                      {
                        "liveChatAuthorBadgeRenderer": {
                          "icon": {"iconType": "VERIFIED"},
                          "tooltip": "Verified",
                          "accessibility": {"accessibilityData": {"label": "Verified"}}
                        }
                      }
                    ]
                  }
                },
                "actionId": "PINNED_ACTION_ID_01"
              }
            }
          }
        }
        """;

    /// <summary>A message with emoji the channel's owner pinned.</summary>
    public const string PinnedByOwner = """
        {
          "addBannerToLiveChatCommand": {
            "bannerRenderer": {
              "liveChatBannerRenderer": {
                "header": {
                  "liveChatBannerHeaderRenderer": {
                    "icon": {"iconType": "KEEP"},
                    "text": {"runs": [{"text": "Pinned by "}, {"text": "@channel7"}]}
                  }
                },
                "contents": {
                  "liveChatTextMessageRenderer": {
                    "message": {
                      "runs": [
                        {"text": "Thank you for the stream!"},
                        {
                          "emoji": {
                            "emojiId": "😳",
                            "shortcuts": [":flushed_face:", ":flushed:"],
                            "searchTerms": ["flushed", "face"],
                            "image": {
                              "thumbnails": [{"url": "https://fonts.gstatic.com/s/e/notoemoji/15.1/1f633/72.png"}],
                              "accessibility": {"accessibilityData": {"label": "😳"}}
                            }
                          }
                        },
                        {
                          "emoji": {
                            "emojiId": "😳",
                            "shortcuts": [":flushed_face:", ":flushed:"],
                            "searchTerms": ["flushed", "face"],
                            "image": {
                              "thumbnails": [{"url": "https://fonts.gstatic.com/s/e/notoemoji/15.1/1f633/72.png"}],
                              "accessibility": {"accessibilityData": {"label": "😳"}}
                            }
                          }
                        },
                        {
                          "emoji": {
                            "emojiId": "😳",
                            "shortcuts": [":flushed_face:", ":flushed:"],
                            "searchTerms": ["flushed", "face"],
                            "image": {
                              "thumbnails": [{"url": "https://fonts.gstatic.com/s/e/notoemoji/15.1/1f633/72.png"}],
                              "accessibility": {"accessibilityData": {"label": "😳"}}
                            }
                          }
                        }
                      ]
                    },
                    "authorName": {"simpleText": "@channel7"},
                    "authorPhoto": {
                      "thumbnails": [
                        {"url": "https://yt3.ggpht.com/image4", "width": 32},
                        {"url": "https://yt3.ggpht.com/image4", "width": 64}
                      ]
                    },
                    "id": "token-8",
                    "timestampUsec": "1776181549619677",
                    "authorBadges": [
                      {
                        "liveChatAuthorBadgeRenderer": {
                          "icon": {"iconType": "VERIFIED"},
                          "tooltip": "Verified",
                          "accessibility": {"accessibilityData": {"label": "Verified"}}
                        }
                      },
                      {
                        "liveChatAuthorBadgeRenderer": {
                          "icon": {"iconType": "OWNER"},
                          "tooltip": "Owner",
                          "accessibility": {"accessibilityData": {"label": "Owner"}}
                        }
                      }
                    ],
                    "authorExternalChannelId": "UCchannel000000000000001"
                  }
                },
                "actionId": "token-9"
              }
            }
          }
        }
        """;

    /// <summary>The stream sends its viewers to another one.</summary>
    public const string RedirectWithVideo = """
        {
          "addBannerToLiveChatCommand": {
            "bannerRenderer": {
              "liveChatBannerRenderer": {
                "contents": {
                  "liveChatBannerRedirectRenderer": {
                    "bannerMessage": {
                      "runs": [
                        {"text": "Don't miss out! People are going to watch something from "},
                        {"text": "@viewer1", "bold": true}
                      ]
                    },
                    "authorPhoto": {
                      "thumbnails": [
                        {"url": "https://yt3.ggpht.com/image2", "width": 32},
                        {"url": "https://yt3.ggpht.com/image2", "width": 64}
                      ]
                    },
                    "inlineActionButton": {
                      "buttonRenderer": {
                        "style": "STYLE_DEFAULT",
                        "text": {"runs": [{"text": "Go now"}]},
                        "command": {
                          "commandMetadata": {"webCommandMetadata": {"url": "/watch?v=OcULALBAXRA"}},
                          "watchEndpoint": {"videoId": "video-00001"}
                        }
                      }
                    }
                  }
                },
                "actionId": "token-5"
              }
            }
          }
        }
        """;

    /// <summary>Another channel's viewers arrive.</summary>
    public const string Raid = """
        {
          "addBannerToLiveChatCommand": {
            "bannerRenderer": {
              "liveChatBannerRenderer": {
                "contents": {
                  "liveChatBannerRedirectRenderer": {
                    "bannerMessage": {
                      "runs": [
                        {"text": "@channel3", "bold": true},
                        {"text": " and their viewers just joined. Say hello!"}
                      ]
                    },
                    "authorPhoto": {
                      "thumbnails": [
                        {"url": "https://yt3.ggpht.com/image3", "width": 32},
                        {"url": "https://yt3.ggpht.com/image3", "width": 64}
                      ]
                    },
                    "inlineActionButton": {
                      "buttonRenderer": {
                        "style": "STYLE_DEFAULT",
                        "text": {"runs": [{"text": "Learn more"}]},
                        "command": {
                          "commandMetadata": {
                            "webCommandMetadata": {"url": "https://support.google.com/youtube/answer/10359590?hl=en"}
                          },
                          "urlEndpoint": {"url": "https://support.google.com/youtube/answer/10359590?hl=en"}
                        }
                      }
                    }
                  }
                },
                "actionId": "token-6"
              }
            }
          }
        }
        """;

    /// <summary>Another channel's viewers arrive, shown for twenty seconds.</summary>
    public const string RaidWithTimeout = """
        {
          "addBannerToLiveChatCommand": {
            "bannerRenderer": {
              "liveChatBannerRenderer": {
                "contents": {
                  "liveChatBannerRedirectRenderer": {
                    "bannerMessage": {
                      "runs": [
                        {"text": "@channel2", "bold": true},
                        {"text": " and their viewers just joined. Say hello!"}
                      ]
                    },
                    "authorPhoto": {
                      "thumbnails": [
                        {"url": "https://yt3.ggpht.com/image5", "width": 32},
                        {"url": "https://yt3.ggpht.com/image5", "width": 64}
                      ]
                    },
                    "inlineActionButton": {
                      "buttonRenderer": {
                        "style": "STYLE_DEFAULT",
                        "text": {"runs": [{"text": "Learn more"}]},
                        "command": {
                          "commandMetadata": {
                            "webCommandMetadata": {"url": "https://support.google.com/youtube/answer/10359590?hl=en"}
                          },
                          "urlEndpoint": {"url": "https://support.google.com/youtube/answer/10359590?hl=en"}
                        }
                      }
                    }
                  }
                },
                "actionId": "token-10"
              }
            }
          }
        }
        """;

    /// <summary>The stream ends and sends its viewers on.</summary>
    public const string RedirectGoNow = """
        {
          "addBannerToLiveChatCommand": {
            "bannerRenderer": {
              "liveChatBannerRenderer": {
                "contents": {
                  "liveChatBannerRedirectRenderer": {
                    "bannerMessage": {
                      "runs": [
                        {"text": "Don't miss out! People are going to watch something from "},
                        {"text": "@channel1", "bold": true}
                      ]
                    },
                    "authorPhoto": {
                      "thumbnails": [
                        {"url": "https://yt3.ggpht.com/image6", "width": 32},
                        {"url": "https://yt3.ggpht.com/image6", "width": 64}
                      ]
                    },
                    "inlineActionButton": {
                      "buttonRenderer": {
                        "style": "STYLE_DEFAULT",
                        "text": {"runs": [{"text": "Go now"}]},
                        "command": {
                          "commandMetadata": {"webCommandMetadata": {"url": "/watch?v=AFcfu7GuxVs"}},
                          "watchEndpoint": {"videoId": "video-00002"}
                        }
                      }
                    }
                  }
                },
                "actionId": "token-11"
              }
            }
          }
        }
        """;

    /// <summary>A summary of the chat written by YouTube.</summary>
    public const string ChatSummary = """
        {
          "addBannerToLiveChatCommand": {
            "bannerRenderer": {
              "liveChatBannerRenderer": {
                "contents": {
                  "liveChatBannerChatSummaryRenderer": {
                    "liveChatSummaryId": "token-7",
                    "chatSummary": {
                      "runs": [
                        {"text": "Chat summary", "bold": true},
                        {"text": "\n"},
                        {"text": "Auto-generated experiment • Quality may vary", "deemphasize": true},
                        {"text": "\n"},
                        {"text": "Viewers are saying happy birthday."}
                      ]
                    },
                    "icon": {"iconType": "SPARK"}
                  }
                },
                "actionId": "token-7"
              }
            }
          }
        }
        """;
}
