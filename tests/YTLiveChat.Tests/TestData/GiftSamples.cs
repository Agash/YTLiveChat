namespace YTLiveChat.Tests.TestData;

/// <summary>Gifts paid with Jewels.</summary>
internal static class GiftSamples
{
    /// <summary>A gift with the sender's and its own image.</summary>
    public const string WithImages = """
        {
          "addChatItemAction": {
            "item": {
              "giftMessageViewModel": {
                "text": {"content": "sent Sparkles"},
                "authorName": {"content": "@viewer4 "},
                "id": "token-17",
                "authorAvatar": {
                  "avatarViewModel": {
                    "image": {
                      "sources": [
                        {"url": "https://yt3.ggpht.com/image12", "width": 32},
                        {"url": "https://yt3.ggpht.com/image12", "width": 64}
                      ]
                    }
                  }
                },
                "giftImage": {
                  "sources": [
                    {
                      "url": "//www.gstatic.com/youtube/img/pdg/gift/assets/sparkles_v2_320x320.png=w480-h480",
                      "width": 480
                    },
                    {
                      "url": "//www.gstatic.com/youtube/img/pdg/gift/assets/sparkles_v2_320x320.png=w640-h640",
                      "width": 640
                    }
                  ]
                },
                "giftImageA11yLabel": "@viewer4 sent a gift, Sparkles"
              }
            }
          }
        }
        """;

    /// <summary>A gift whose text has its price.</summary>
    public const string WithJewels = """
        {
          "addChatItemAction": {
            "item": {
              "giftMessageViewModel": {
                "text": {"content": "sent Gold coin for 10 Jewels"},
                "authorName": {"content": "@viewer5 "},
                "image": {"sources": [{"clientResource": {"imageName": "GIFT", "imageColor": 4294901760}}]},
                "id": "token-18"
              }
            }
          }
        }
        """;

    /// <summary>A gift sent five times: the popup, the one message in the chat and the popup's four updates.</summary>
    public static string[] Combo() =>
        [
            """
            {
              "updateOrAddInteractivityWidgetAction": {
                "widgetRenderer": {
                  "interactivityWidgetRenderer": {
                    "id": "token-19",
                    "timeoutMs": 3000,
                    "content": {
                      "giftAttributionItemViewModel": {
                        "id": "token-19",
                        "authorName": {"content": "@viewer6"},
                        "attributionImage": {
                          "sources": [
                            {
                              "url": "//www.gstatic.com/youtube/img/pdg/gift/assets/snowflake_heart.png=w80-h80",
                              "width": 80
                            },
                            {
                              "url": "//www.gstatic.com/youtube/img/pdg/gift/assets/snowflake_heart.png=w320-h320",
                              "width": 320
                            }
                          ]
                        }
                      },
                      "elementRenderer": {
                        "compatibilityOptions": {"liveChatAuthorExternalChannelId": "UCcombosender0000000000"}
                      }
                    },
                    "type": "INTERACTIVITY_WIDGET_TYPE_GIFT"
                  }
                }
              }
            }
            """,
            """
            {
              "addChatItemAction": {
                "item": {
                  "giftMessageViewModel": {
                    "text": {"content": "sent Snowflake heart"},
                    "authorName": {"content": "@viewer6 "},
                    "id": "token-20",
                    "giftImage": {
                      "sources": [
                        {
                          "url": "//www.gstatic.com/youtube/img/pdg/gift/assets/snowflake_heart.png=w480-h480",
                          "width": 480
                        },
                        {
                          "url": "//www.gstatic.com/youtube/img/pdg/gift/assets/snowflake_heart.png=w640-h640",
                          "width": 640
                        }
                      ]
                    }
                  }
                }
              }
            }
            """,
            """
            {
              "updateOrAddInteractivityWidgetAction": {
                "widgetRenderer": {
                  "interactivityWidgetRenderer": {
                    "id": "token-19",
                    "timeoutMs": 3000,
                    "content": {
                      "giftAttributionItemViewModel": {
                        "id": "token-19",
                        "authorName": {"content": "@viewer6"},
                        "attributionImage": {
                          "sources": [
                            {
                              "url": "//www.gstatic.com/youtube/img/pdg/gift/assets/snowflake_heart.png=w80-h80",
                              "width": 80
                            },
                            {
                              "url": "//www.gstatic.com/youtube/img/pdg/gift/assets/snowflake_heart.png=w320-h320",
                              "width": 320
                            }
                          ]
                        },
                        "comboCount": 2
                      },
                      "elementRenderer": {
                        "compatibilityOptions": {"liveChatAuthorExternalChannelId": "UCcombosender0000000000"}
                      }
                    },
                    "type": "INTERACTIVITY_WIDGET_TYPE_GIFT"
                  }
                }
              }
            }
            """,
            """
            {
              "updateOrAddInteractivityWidgetAction": {
                "widgetRenderer": {
                  "interactivityWidgetRenderer": {
                    "id": "token-19",
                    "timeoutMs": 3000,
                    "content": {
                      "giftAttributionItemViewModel": {
                        "id": "token-19",
                        "authorName": {"content": "@viewer6"},
                        "attributionImage": {
                          "sources": [
                            {
                              "url": "//www.gstatic.com/youtube/img/pdg/gift/assets/snowflake_heart.png=w80-h80",
                              "width": 80
                            },
                            {
                              "url": "//www.gstatic.com/youtube/img/pdg/gift/assets/snowflake_heart.png=w320-h320",
                              "width": 320
                            }
                          ]
                        },
                        "comboCount": 3
                      },
                      "elementRenderer": {
                        "compatibilityOptions": {"liveChatAuthorExternalChannelId": "UCcombosender0000000000"}
                      }
                    },
                    "type": "INTERACTIVITY_WIDGET_TYPE_GIFT"
                  }
                }
              }
            }
            """,
            """
            {
              "updateOrAddInteractivityWidgetAction": {
                "widgetRenderer": {
                  "interactivityWidgetRenderer": {
                    "id": "token-19",
                    "timeoutMs": 3000,
                    "content": {
                      "giftAttributionItemViewModel": {
                        "id": "token-19",
                        "authorName": {"content": "@viewer6"},
                        "attributionImage": {
                          "sources": [
                            {
                              "url": "//www.gstatic.com/youtube/img/pdg/gift/assets/snowflake_heart.png=w80-h80",
                              "width": 80
                            },
                            {
                              "url": "//www.gstatic.com/youtube/img/pdg/gift/assets/snowflake_heart.png=w320-h320",
                              "width": 320
                            }
                          ]
                        },
                        "comboCount": 4
                      },
                      "elementRenderer": {
                        "compatibilityOptions": {"liveChatAuthorExternalChannelId": "UCcombosender0000000000"}
                      }
                    },
                    "type": "INTERACTIVITY_WIDGET_TYPE_GIFT"
                  }
                }
              }
            }
            """,
            """
            {
              "updateOrAddInteractivityWidgetAction": {
                "widgetRenderer": {
                  "interactivityWidgetRenderer": {
                    "id": "token-19",
                    "timeoutMs": 3000,
                    "content": {
                      "giftAttributionItemViewModel": {
                        "id": "token-19",
                        "authorName": {"content": "@viewer6"},
                        "attributionImage": {
                          "sources": [
                            {
                              "url": "//www.gstatic.com/youtube/img/pdg/gift/assets/snowflake_heart.png=w80-h80",
                              "width": 80
                            },
                            {
                              "url": "//www.gstatic.com/youtube/img/pdg/gift/assets/snowflake_heart.png=w320-h320",
                              "width": 320
                            }
                          ]
                        },
                        "comboCount": 5
                      },
                      "elementRenderer": {
                        "compatibilityOptions": {"liveChatAuthorExternalChannelId": "UCcombosender0000000000"}
                      }
                    },
                    "type": "INTERACTIVITY_WIDGET_TYPE_GIFT"
                  }
                }
              }
            }
            """,
        ];

    /// <summary>A gift pinned for two minutes, its animation over the chat and its popup.</summary>
    public static string[] PinnedWithAnimation() =>
        [
            """
            {
              "addLiveChatTickerItemAction": {
                "item": {
                  "liveChatTickerSponsorItemRenderer": {
                    "id": "token-21",
                    "durationSec": 120,
                    "showItemEndpoint": {
                      "showLiveChatItemEndpoint": {
                        "renderer": {
                          "liveChatPaidStickerRenderer": {
                            "id": "token-21",
                            "authorName": {"simpleText": "@viewer7"},
                            "authorExternalChannelId": "UCdeersender00000000000",
                            "authorNameTextColor": 4294967295,
                            "backgroundGradient": {"colors": [4289265919, 4287007228, 4288980735]}
                          }
                        }
                      }
                    },
                    "authorExternalChannelId": "UCdeersender00000000000",
                    "fullDurationSec": 120
                  }
                },
                "durationSec": "120"
              }
            }
            """,
            """
            {
              "addInteractivityWidgetAction": {
                "widgetRenderer": {
                  "interactivityWidgetRenderer": {
                    "id": "token-21",
                    "timeoutMs": 6000,
                    "content": {
                      "giftOverlayItemViewModel": {"id": "token-21"},
                      "elementRenderer": {
                        "compatibilityOptions": {"liveChatAuthorExternalChannelId": "UCdeersender00000000000"}
                      }
                    },
                    "type": "INTERACTIVITY_WIDGET_TYPE_GIFT"
                  }
                },
                "companionWidgetRenderer": {
                  "interactivityWidgetRenderer": {
                    "id": "token-22",
                    "timeoutMs": 6000,
                    "content": {
                      "giftAttributionItemViewModel": {
                        "id": "token-22",
                        "authorName": {"content": "@viewer7"},
                        "attributionImage": {
                          "sources": [
                            {"url": "//www.gstatic.com/youtube/img/pdg/gift/assets/oh_deer.png=w80-h80", "width": 80},
                            {"url": "//www.gstatic.com/youtube/img/pdg/gift/assets/oh_deer.png=w320-h320", "width": 320}
                          ]
                        }
                      },
                      "elementRenderer": {
                        "compatibilityOptions": {"liveChatAuthorExternalChannelId": "UCdeersender00000000000"}
                      }
                    },
                    "type": "INTERACTIVITY_WIDGET_TYPE_GIFT"
                  }
                }
              }
            }
            """,
            """
            {
              "addChatItemAction": {
                "item": {
                  "giftMessageViewModel": {
                    "text": {"content": "sent Oh deer"},
                    "authorName": {"content": "@viewer7 "},
                    "id": "token-21",
                    "giftImage": {
                      "sources": [
                        {"url": "//www.gstatic.com/youtube/img/pdg/gift/assets/oh_deer.png=w480-h480", "width": 480},
                        {"url": "//www.gstatic.com/youtube/img/pdg/gift/assets/oh_deer.png=w640-h640", "width": 640}
                      ]
                    }
                  }
                }
              }
            }
            """,
        ];
}
