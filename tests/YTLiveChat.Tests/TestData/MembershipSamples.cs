namespace YTLiveChat.Tests.TestData;

/// <summary>Memberships.</summary>
internal static class MembershipSamples
{
    /// <summary>A member for 27 months, with a message.</summary>
    public const string Milestone = """
        {
          "headerPrimaryText": {"runs": [{"text": "Member for "}, {"text": "27"}, {"text": " months"}]},
          "headerSubtext": {"simpleText": "The Level"},
          "message": {"runs": [{"text": "Hope all is well"}]},
          "id": "MILESTONE_ID_27M",
          "timestampUsec": "1776033641718643",
          "authorName": {"simpleText": "MilestoneUser27"},
          "authorPhoto": {"thumbnails": [{"url": "https://yt3.ggpht.com/image13"}]},
          "authorBadges": [
            {
              "liveChatAuthorBadgeRenderer": {
                "customThumbnail": {"thumbnails": [{"url": "https://yt3.ggpht.com/image14"}]},
                "tooltip": "Member (2 years)"
              }
            }
          ],
          "authorExternalChannelId": "UC_CHANNEL_ID_MILESTONE_27M"
        }
        """;

    /// <summary>A new member; the level is in the welcome.</summary>
    public const string New = """
        {
          "id": "NEW_MEMBER_CHICKEN_ID",
          "timestampUsec": "1776033641718643",
          "authorExternalChannelId": "token-23",
          "headerSubtext": {"runs": [{"text": "Welcome to "}, {"text": "The Level"}, {"text": "!"}]},
          "authorName": {"simpleText": "NewMember"},
          "authorPhoto": {"thumbnails": [{"url": "https://yt3.ggpht.com/image17"}]},
          "authorBadges": [
            {
              "liveChatAuthorBadgeRenderer": {
                "customThumbnail": {"thumbnails": [{"url": "https://yt3.ggpht.com/image18"}]},
                "tooltip": "Member (6 months)",
                "accessibility": {"accessibilityData": {"label": "Member (6 months)"}}
              }
            }
          ]
        }
        """;

    /// <summary>A new member with the badge of one.</summary>
    public const string NewWithBadge = """
        {
          "id": "token-1",
          "timestampUsec": "1771231835991083",
          "authorExternalChannelId": "UCchannel000000000000001",
          "headerSubtext": {"runs": [{"text": "Welcome to "}, {"text": "the Level"}, {"text": "!"}]},
          "authorName": {"simpleText": "@viewer1"},
          "authorPhoto": {
            "thumbnails": [
              {"url": "https://yt3.ggpht.com/image1", "width": 32},
              {"url": "https://yt3.ggpht.com/image1", "width": 64}
            ]
          },
          "authorBadges": [
            {
              "liveChatAuthorBadgeRenderer": {
                "customThumbnail": {
                  "thumbnails": [
                    {"url": "https://yt3.ggpht.com/image2", "width": 16},
                    {"url": "https://yt3.ggpht.com/image2", "width": 32}
                  ]
                },
                "tooltip": "New member",
                "accessibility": {"accessibilityData": {"label": "New member"}}
              }
            }
          ]
        }
        """;

    /// <summary>A new member, in Japanese.</summary>
    public const string NewInAnotherLanguage = """
        {
          "id": "NEW_MEMBER_LOCALIZED_3RUNS",
          "timestampUsec": "1776033641718643",
          "authorExternalChannelId": "UC_NEW_MEMBER_LOCALIZED_01",
          "headerSubtext": {"runs": [{"text": "ようこそ "}, {"text": "レベル"}, {"text": "！"}]},
          "authorName": {"simpleText": "@viewer9"},
          "authorPhoto": {"thumbnails": [{"url": "https://yt3.ggpht.com/image21"}]},
          "authorBadges": [
            {
              "liveChatAuthorBadgeRenderer": {
                "customThumbnail": {"thumbnails": [{"url": "https://yt3.ggpht.com/image22"}]},
                "tooltip": "New member",
                "accessibility": {"accessibilityData": {"label": "New member"}}
              }
            }
          ]
        }
        """;

    /// <summary>A returning member.</summary>
    public const string NewWithOldBadge = """
        {
          "id": "token-25",
          "timestampUsec": "1771236235800174",
          "authorExternalChannelId": "UCchannel000000000000005",
          "headerSubtext": {"runs": [{"text": "Welcome to "}, {"text": "A Level"}, {"text": "!"}]},
          "authorName": {"simpleText": "@viewer10"},
          "authorPhoto": {
            "thumbnails": [
              {"url": "https://yt3.ggpht.com/image23", "width": 32},
              {"url": "https://yt3.ggpht.com/image23", "width": 64}
            ]
          },
          "authorBadges": [
            {
              "liveChatAuthorBadgeRenderer": {
                "customThumbnail": {
                  "thumbnails": [
                    {"url": "https://yt3.ggpht.com/image24", "width": 16},
                    {"url": "https://yt3.ggpht.com/image24", "width": 32}
                  ]
                },
                "tooltip": "Member (1 year)",
                "accessibility": {"accessibilityData": {"label": "Member (1 year)"}}
              }
            }
          ]
        }
        """;

    /// <summary>One membership given.</summary>
    public const string GivesOne = """
        {
          "header": {
            "liveChatSponsorshipsHeaderRenderer": {
              "authorName": {"simpleText": "AGiver"},
              "authorPhoto": {"thumbnails": [{"url": "https://yt3.ggpht.com/image25"}]},
              "primaryText": {
                "runs": [
                  {"text": "Sent "},
                  {"text": "1"},
                  {"text": " "},
                  {"text": "raid"},
                  {"text": " gift memberships"}
                ]
              }
            }
          },
          "id": "GIFT_PURCHASE_ID_KELLY",
          "timestampUsec": "1776033641718643",
          "authorExternalChannelId": "UC_CHANNEL_ID_GIFTER_KELLY"
        }
        """;

    /// <summary>A moderator gives twenty.</summary>
    public const string GivesTwenty = """
        {
          "header": {
            "liveChatSponsorshipsHeaderRenderer": {
              "authorName": {"simpleText": "AModGiver"},
              "authorPhoto": {"thumbnails": [{"url": "https://yt3.ggpht.com/image26"}]},
              "primaryText": {
                "runs": [
                  {"text": "Sent "},
                  {"text": "20"},
                  {"text": " "},
                  {"text": "raid"},
                  {"text": " gift memberships"}
                ]
              },
              "authorBadges": [
                {"liveChatAuthorBadgeRenderer": {"icon": {"iconType": "MODERATOR"}, "tooltip": "Moderator"}},
                {
                  "liveChatAuthorBadgeRenderer": {
                    "customThumbnail": {"thumbnails": [{"url": "https://yt3.ggpht.com/image27"}]},
                    "tooltip": "Member (2 months)"
                  }
                }
              ]
            }
          },
          "id": "GIFT_PURCHASE_ID_WHITT",
          "timestampUsec": "1776033641718643",
          "authorExternalChannelId": "UC_CHANNEL_ID_GIFTER_WHITT"
        }
        """;

    /// <summary>Five given.</summary>
    public const string GivesFive = """
        {
          "header": {
            "liveChatSponsorshipsHeaderRenderer": {
              "authorName": {"simpleText": "AnotherGiver"},
              "authorPhoto": {"thumbnails": [{"url": "https://yt3.ggpht.com/image28"}]},
              "primaryText": {
                "runs": [
                  {"text": "Sent "},
                  {"text": "5"},
                  {"text": " "},
                  {"text": "raid"},
                  {"text": " gift memberships"}
                ]
              }
            }
          },
          "id": "GIFT_PURCHASE_ID_JANA",
          "timestampUsec": "1776033641718643",
          "authorExternalChannelId": "UC_CHANNEL_ID_GIFTER_JANA"
        }
        """;

    /// <summary>A moderator gives fifty.</summary>
    public const string GivesFifty = """
        {
          "header": {
            "liveChatSponsorshipsHeaderRenderer": {
              "authorName": {"simpleText": "AnotherModGiver"},
              "authorPhoto": {"thumbnails": [{"url": "https://yt3.ggpht.com/image29"}]},
              "primaryText": {
                "runs": [
                  {"text": "Sent "},
                  {"text": "50"},
                  {"text": " "},
                  {"text": "raid"},
                  {"text": " gift memberships"}
                ]
              },
              "authorBadges": [
                {"liveChatAuthorBadgeRenderer": {"icon": {"iconType": "MODERATOR"}, "tooltip": "Moderator"}},
                {
                  "liveChatAuthorBadgeRenderer": {
                    "customThumbnail": {"thumbnails": [{"url": "https://yt3.ggpht.com/image30"}]},
                    "tooltip": "Member (6 months)"
                  }
                }
              ]
            }
          },
          "id": "GIFT_PURCHASE_ID_DERPICKIE",
          "timestampUsec": "1776033641718643",
          "authorExternalChannelId": "UC_CHANNEL_ID_GIFTER_DERPICKIE"
        }
        """;

    /// <summary>A membership received.</summary>
    public const string Receives = """
        {
          "message": {
            "runs": [
              {"text": "received a gift membership by ", "italics": true},
              {"text": "A Giver", "bold": true, "italics": true}
            ]
          },
          "id": "GIFT_REDEMPTION_ID_HIKARI",
          "timestampUsec": "1776033641718643",
          "authorName": {"simpleText": "ARecipient"},
          "authorPhoto": {"thumbnails": [{"url": "https://yt3.ggpht.com/image31"}]},
          "authorExternalChannelId": "UC_CHANNEL_ID_RECIPIENT_HIKARI"
        }
        """;

    /// <summary>A member takes a higher level.</summary>
    public const string Upgraded = """
        {
          "id": "token-26",
          "timestampUsec": "1776280547006206",
          "authorExternalChannelId": "UCchannel000000000000006",
          "headerSubtext": {"runs": [{"text": "Upgraded membership to "}, {"text": "Second Level"}, {"text": "!"}]},
          "authorName": {"simpleText": "@viewer11"},
          "authorPhoto": {
            "thumbnails": [
              {"url": "https://yt3.ggpht.com/image33", "width": 32},
              {"url": "https://yt3.ggpht.com/image33", "width": 64}
            ]
          },
          "authorBadges": [
            {
              "liveChatAuthorBadgeRenderer": {
                "customThumbnail": {
                  "thumbnails": [
                    {"url": "https://yt3.ggpht.com/image34", "width": 16},
                    {"url": "https://yt3.ggpht.com/image34", "width": 32}
                  ]
                },
                "tooltip": "Member (1 year)",
                "accessibility": {"accessibilityData": {"label": "Member (1 year)"}}
              }
            }
          ]
        }
        """;

    /// <summary>A new member of a level that ends with an exclamation mark.</summary>
    public const string NewWithExclamationMark = """
        {
          "id": "NEW_MEMBER_RAT_BOSS_ID",
          "timestampUsec": "1776033641718643",
          "authorExternalChannelId": "UC_CHANNEL_ID_RAT_BOSS",
          "headerSubtext": {"simpleText": "Welcome to The Level!!"},
          "authorName": {"simpleText": "NewMember"},
          "authorPhoto": {"thumbnails": [{"url": "https://yt3.ggpht.com/image35"}]},
          "authorBadges": [
            {
              "liveChatAuthorBadgeRenderer": {
                "customThumbnail": {"thumbnails": [{"url": "https://yt3.ggpht.com/image36"}]},
                "tooltip": "Member (1 month)",
                "accessibility": {"accessibilityData": {"label": "Member (1 month)"}}
              }
            }
          ]
        }
        """;
}
