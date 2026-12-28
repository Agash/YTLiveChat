namespace YTLiveChat.Tests.TestData;

/// <summary>Super Chats, Super Stickers and the ticker above the chat.</summary>
internal static class SuperChatSamples
{
    /// <summary>A Super Chat with a message.</summary>
    public const string Message = """
        {
          "message": {"runs": [{"text": "Great stream! Keep it up!"}]},
          "purchaseAmountText": {"simpleText": "$10.00"},
          "headerBackgroundColor": 4294947584,
          "headerTextColor": 3741319168,
          "bodyBackgroundColor": 4294953512,
          "bodyTextColor": 3741319168,
          "authorNameTextColor": 2315255808,
          "id": "SC_ID_PAID_MSG_01",
          "timestampUsec": "1776033641718643",
          "authorName": {"simpleText": "SuperFanPaidMsg1"},
          "authorPhoto": {"thumbnails": [{"url": "https://yt3.ggpht.com/image50"}]},
          "authorExternalChannelId": "UC_CHANNEL_ID_SF_PM_01"
        }
        """;

    /// <summary>A member's Super Sticker.</summary>
    public const string Sticker = """
        {
          "addChatItemAction": {
            "item": {
              "liveChatPaidStickerRenderer": {
                "id": "token-34",
                "timestampUsec": "1776008178412469",
                "authorPhoto": {
                  "thumbnails": [
                    {"url": "https://yt3.ggpht.com/image53", "width": 32},
                    {"url": "https://yt3.ggpht.com/image53", "width": 64}
                  ]
                },
                "authorName": {"simpleText": "@viewer19"},
                "authorExternalChannelId": "UCchannel000000000000012",
                "sticker": {
                  "thumbnails": [
                    {"url": "https://yt3.ggpht.com/image54", "width": 104},
                    {"url": "https://yt3.ggpht.com/image54", "width": 208}
                  ],
                  "accessibility": {
                    "accessibilityData": {
                      "label": "Sunglasses perpetually fall onto video game controller's proud face"
                    }
                  }
                },
                "authorBadges": [
                  {
                    "liveChatAuthorBadgeRenderer": {
                      "customThumbnail": {
                        "thumbnails": [
                          {"url": "https://yt3.ggpht.com/image55", "width": 16},
                          {"url": "https://yt3.ggpht.com/image55", "width": 32}
                        ]
                      },
                      "tooltip": "Member (3 years)",
                      "accessibility": {"accessibilityData": {"label": "Member (3 years)"}}
                    }
                  }
                ],
                "purchaseAmountText": {"simpleText": "¥1,600"},
                "backgroundColor": 4294953512,
                "authorNameTextColor": 2315255808
              }
            }
          }
        }
        """;

    /// <summary>A Super Sticker with YouTube's note that it is the first.</summary>
    public const string StickerWithNote = """
        {
          "addChatItemAction": {
            "item": {
              "liveChatPaidStickerRenderer": {
                "id": "token-35",
                "timestampUsec": "1776778145964447",
                "authorPhoto": {
                  "thumbnails": [
                    {"url": "https://yt3.ggpht.com/image56", "width": 32},
                    {"url": "https://yt3.ggpht.com/image56", "width": 64}
                  ]
                },
                "authorName": {"simpleText": "@viewer20"},
                "authorExternalChannelId": "UCchannel000000000000013",
                "sticker": {
                  "thumbnails": [
                    {"url": "https://yt3.ggpht.com/image57", "width": 40},
                    {"url": "https://yt3.ggpht.com/image57", "width": 80}
                  ],
                  "accessibility": {"accessibilityData": {"label": "Beaming face with smiling eyes"}}
                },
                "purchaseAmountText": {"simpleText": "NT$14.00"},
                "backgroundColor": 4280191205,
                "authorNameTextColor": 3019898879
              }
            }
          }
        }
        """;

    /// <summary>The ticker entry of a Super Chat.</summary>
    public const string Ticker = """
        {
          "addLiveChatTickerItemAction": {
            "item": {
              "liveChatTickerPaidMessageItemRenderer": {
                "id": "token-31",
                "durationSec": 111,
                "authorPhoto": {
                  "thumbnails": [{"url": "https://yt3.ggpht.com/image44", "width": 64}],
                  "accessibility": {"accessibilityData": {"label": "@viewer16"}}
                },
                "showItemEndpoint": {
                  "showLiveChatItemEndpoint": {
                    "renderer": {
                      "liveChatPaidMessageRenderer": {
                        "id": "token-31",
                        "timestampUsec": "1771238008473570",
                        "authorName": {"simpleText": "@viewer16"},
                        "authorPhoto": {"thumbnails": [{"url": "https://yt3.ggpht.com/image44", "width": 64}]},
                        "purchaseAmountText": {"simpleText": "¥500"},
                        "message": {
                          "runs": [
                            {"text": "So cute"},
                            {
                              "emoji": {
                                "emojiId": "🫶",
                                "shortcuts": [":heart_hands:"],
                                "searchTerms": ["heart", "hands"],
                                "image": {
                                  "thumbnails": [
                                    {"url": "https://fonts.gstatic.com/s/e/notoemoji/15.1/1faf6/72.png"}
                                  ],
                                  "accessibility": {"accessibilityData": {"label": "🫶"}}
                                }
                              }
                            },
                            {"text": "So good"}
                          ]
                        },
                        "headerBackgroundColor": 4278239141,
                        "headerTextColor": 4278190080,
                        "bodyBackgroundColor": 4280150454,
                        "bodyTextColor": 4278190080,
                        "authorExternalChannelId": "UCchannel000000000000009",
                        "authorNameTextColor": 2315255808,
                        "authorBadges": [
                          {
                            "liveChatAuthorBadgeRenderer": {
                              "customThumbnail": {
                                "thumbnails": [{"url": "https://yt3.ggpht.com/image45", "width": 16}]
                              },
                              "tooltip": "Member (6 months)",
                              "accessibility": {"accessibilityData": {"label": "Member (6 months)"}}
                            }
                          }
                        ]
                      }
                    }
                  }
                }
              }
            },
            "durationSec": "111"
          }
        }
        """;

    /// <summary>A ticker entry with the author's handle on the outside.</summary>
    public const string TickerWithHandle = """
        {
          "addLiveChatTickerItemAction": {
            "item": {
              "liveChatTickerPaidMessageItemRenderer": {
                "id": "token-32",
                "authorPhoto": {
                  "thumbnails": [
                    {"url": "https://yt3.ggpht.com/image46", "width": 32},
                    {"url": "https://yt3.ggpht.com/image46", "width": 64}
                  ],
                  "accessibility": {"accessibilityData": {"label": "@viewer17"}}
                },
                "durationSec": 1774,
                "showItemEndpoint": {
                  "showLiveChatItemEndpoint": {
                    "renderer": {
                      "liveChatPaidMessageRenderer": {
                        "id": "token-32",
                        "timestampUsec": "1776006759909883",
                        "authorName": {"simpleText": "@viewer17"},
                        "authorPhoto": {
                          "thumbnails": [
                            {"url": "https://yt3.ggpht.com/image46", "width": 32},
                            {"url": "https://yt3.ggpht.com/image46", "width": 64}
                          ]
                        },
                        "purchaseAmountText": {"simpleText": "¥5,630"},
                        "message": {"runs": [{"text": "Happy anniversary"}]},
                        "headerBackgroundColor": 4287349200,
                        "headerTextColor": 4294967295,
                        "bodyBackgroundColor": 4293467747,
                        "bodyTextColor": 4278190080,
                        "authorExternalChannelId": "UCchannel000000000000010",
                        "authorNameTextColor": 2315255808,
                        "authorBadges": [
                          {
                            "liveChatAuthorBadgeRenderer": {
                              "customThumbnail": {
                                "thumbnails": [
                                  {"url": "https://yt3.ggpht.com/image47", "width": 16},
                                  {"url": "https://yt3.ggpht.com/image47", "width": 32}
                                ]
                              },
                              "tooltip": "Member (1 year)",
                              "accessibility": {"accessibilityData": {"label": "Member (1 year)"}}
                            }
                          }
                        ]
                      }
                    }
                  }
                },
                "authorExternalChannelId": "UCchannel000000000000010",
                "fullDurationSec": 1800,
                "authorUsername": {"simpleText": "@viewer17"}
              }
            },
            "durationSec": "1774"
          }
        }
        """;

    /// <summary>The ticker entry of a member.</summary>
    public const string MemberTicker = """
        {
          "addLiveChatTickerItemAction": {
            "item": {
              "liveChatTickerSponsorItemRenderer": {
                "id": "token-33",
                "showItemEndpoint": {
                  "showLiveChatItemEndpoint": {
                    "renderer": {
                      "liveChatMembershipItemRenderer": {
                        "id": "token-33",
                        "timestampUsec": "1771237989676166",
                        "authorExternalChannelId": "UCchannel000000000000011",
                        "headerPrimaryText": {"runs": [{"text": "Member for "}, {"text": "7"}, {"text": " months"}]},
                        "headerSubtext": {"simpleText": "The Level"},
                        "message": {"runs": [{"text": "I love it"}]},
                        "authorName": {"simpleText": "@viewer18"},
                        "authorPhoto": {"thumbnails": [{"url": "https://yt3.ggpht.com/image48", "width": 64}]},
                        "authorBadges": [
                          {
                            "liveChatAuthorBadgeRenderer": {
                              "customThumbnail": {
                                "thumbnails": [{"url": "https://yt3.ggpht.com/image45", "width": 16}]
                              },
                              "tooltip": "Member (6 months)",
                              "accessibility": {"accessibilityData": {"label": "Member (6 months)"}}
                            }
                          }
                        ]
                      }
                    }
                  }
                }
              }
            },
            "durationSec": "92"
          }
        }
        """;

    /// <summary>The ticker entry of given memberships.</summary>
    public const string GivenMembershipsTicker = """
        {
          "addLiveChatTickerItemAction": {
            "item": {
              "liveChatTickerSponsorItemRenderer": {
                "id": "token-29",
                "sponsorPhoto": {
                  "thumbnails": [
                    {"url": "https://yt3.ggpht.com/image39", "width": 32},
                    {"url": "https://yt3.ggpht.com/image39", "width": 64}
                  ]
                },
                "durationSec": 353,
                "showItemEndpoint": {
                  "showLiveChatItemEndpoint": {
                    "renderer": {
                      "liveChatSponsorshipsGiftPurchaseAnnouncementRenderer": {
                        "authorExternalChannelId": "UCchannel000000000000007",
                        "header": {
                          "liveChatSponsorshipsHeaderRenderer": {
                            "authorName": {"simpleText": "@viewer14"},
                            "authorPhoto": {
                              "thumbnails": [
                                {"url": "https://yt3.ggpht.com/image39", "width": 32},
                                {"url": "https://yt3.ggpht.com/image39", "width": 64}
                              ]
                            },
                            "primaryText": {
                              "runs": [
                                {"text": "Sent ", "bold": true},
                                {"text": "10", "bold": true},
                                {"text": " ", "bold": true},
                                {"text": "A Channel", "bold": true},
                                {"text": " gift memberships", "bold": true}
                              ]
                            },
                            "authorBadges": [
                              {
                                "liveChatAuthorBadgeRenderer": {
                                  "customThumbnail": {
                                    "thumbnails": [
                                      {"url": "https://yt3.ggpht.com/image40", "width": 16},
                                      {"url": "https://yt3.ggpht.com/image40", "width": 32}
                                    ]
                                  },
                                  "tooltip": "Member (1 year)",
                                  "accessibility": {"accessibilityData": {"label": "Member (1 year)"}}
                                }
                              }
                            ],
                            "image": {"thumbnails": [{"url": "https://yt3.ggpht.com/image41"}]}
                          }
                        }
                      }
                    }
                  }
                },
                "authorExternalChannelId": "UCchannel000000000000007",
                "fullDurationSec": 1800
              }
            },
            "durationSec": "353"
          }
        }
        """;
}
