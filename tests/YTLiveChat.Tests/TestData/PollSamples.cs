namespace YTLiveChat.Tests.TestData;

/// <summary>Polls.</summary>
internal static class PollSamples
{
    /// <summary>A poll that opens; its choices have no share yet.</summary>
    public const string Opened = """
        {
          "showLiveChatActionPanelAction": {
            "panelToShow": {
              "liveChatActionPanelRenderer": {
                "contents": {
                  "pollRenderer": {
                    "choices": [
                      {"text": {"runs": [{"text": "A"}]}, "selected": false},
                      {"text": {"runs": [{"text": "B"}]}, "selected": false}
                    ],
                    "liveChatPollId": "token-13",
                    "header": {
                      "pollHeaderRenderer": {
                        "thumbnail": {
                          "thumbnails": [
                            {"url": "https://yt3.ggpht.com/image9", "width": 32},
                            {"url": "https://yt3.ggpht.com/image9", "width": 64}
                          ]
                        },
                        "metadataText": {
                          "runs": [
                            {"text": "@channel5"},
                            {"text": " • "},
                            {"text": "just now"},
                            {"text": " • "},
                            {"text": "0 votes"}
                          ]
                        },
                        "liveChatPollType": "LIVE_CHAT_POLL_TYPE_CREATOR"
                      }
                    }
                  }
                },
                "id": "token-13"
              }
            }
          }
        }
        """;

    /// <summary>The poll whose course the next samples show.</summary>
    public const string OpenedByOwner = """
        {
          "showLiveChatActionPanelAction": {
            "panelToShow": {
              "liveChatActionPanelRenderer": {
                "contents": {
                  "pollRenderer": {
                    "choices": [
                      {"text": {"runs": [{"text": "A"}]}, "selected": false},
                      {"text": {"runs": [{"text": "B"}]}, "selected": false}
                    ],
                    "liveChatPollId": "token-14",
                    "header": {
                      "pollHeaderRenderer": {
                        "pollQuestion": {"runs": [{"text": "A or B?"}]},
                        "thumbnail": {
                          "thumbnails": [
                            {"url": "https://yt3.ggpht.com/image10", "width": 32},
                            {"url": "https://yt3.ggpht.com/image10", "width": 64}
                          ]
                        },
                        "metadataText": {
                          "runs": [
                            {"text": "@channel4"},
                            {"text": " • "},
                            {"text": "just now"},
                            {"text": " • "},
                            {"text": "0 votes"}
                          ]
                        },
                        "liveChatPollType": "LIVE_CHAT_POLL_TYPE_CREATOR"
                      }
                    }
                  }
                },
                "id": "token-14"
              }
            }
          }
        }
        """;

    /// <summary>The poll before the first vote.</summary>
    public const string WithoutVotes = """
        {
          "updateLiveChatPollAction": {
            "pollToUpdate": {
              "pollRenderer": {
                "choices": [
                  {"text": {"runs": [{"text": "A"}]}, "selected": false, "voteRatio": 0},
                  {"text": {"runs": [{"text": "B"}]}, "selected": false, "voteRatio": 0}
                ],
                "liveChatPollId": "token-14",
                "header": {
                  "pollHeaderRenderer": {
                    "pollQuestion": {"runs": [{"text": "A or B?"}]},
                    "thumbnail": {
                      "thumbnails": [
                        {"url": "https://yt3.ggpht.com/image10", "width": 32},
                        {"url": "https://yt3.ggpht.com/image10", "width": 64}
                      ]
                    },
                    "metadataText": {
                      "runs": [
                        {"text": "@channel4"},
                        {"text": " • "},
                        {"text": "just now"},
                        {"text": " • "},
                        {"text": "0 votes"}
                      ]
                    },
                    "liveChatPollType": "LIVE_CHAT_POLL_TYPE_CREATOR"
                  }
                }
              }
            }
          }
        }
        """;

    /// <summary>The poll after ten minutes.</summary>
    public const string HalfWay = """
        {
          "updateLiveChatPollAction": {
            "pollToUpdate": {
              "pollRenderer": {
                "choices": [
                  {"text": {"runs": [{"text": "A"}]}, "selected": false, "voteRatio": 0.4547545909881592},
                  {"text": {"runs": [{"text": "B"}]}, "selected": false, "voteRatio": 0.5452454090118408}
                ],
                "liveChatPollId": "token-14",
                "header": {
                  "pollHeaderRenderer": {
                    "pollQuestion": {"runs": [{"text": "A or B?"}]},
                    "thumbnail": {
                      "thumbnails": [
                        {"url": "https://yt3.ggpht.com/image10", "width": 32},
                        {"url": "https://yt3.ggpht.com/image10", "width": 64}
                      ]
                    },
                    "metadataText": {
                      "runs": [
                        {"text": "@channel4"},
                        {"text": " • "},
                        {"text": "10 min ago"},
                        {"text": " • "},
                        {"text": "1,301 votes"}
                      ]
                    },
                    "liveChatPollType": "LIVE_CHAT_POLL_TYPE_CREATOR"
                  }
                }
              }
            }
          }
        }
        """;

    /// <summary>The poll after twenty minutes.</summary>
    public const string AtTheEnd = """
        {
          "updateLiveChatPollAction": {
            "pollToUpdate": {
              "pollRenderer": {
                "choices": [
                  {"text": {"runs": [{"text": "A"}]}, "selected": false, "voteRatio": 0.4680527448654175},
                  {"text": {"runs": [{"text": "B"}]}, "selected": false, "voteRatio": 0.5319472551345825}
                ],
                "liveChatPollId": "token-14",
                "header": {
                  "pollHeaderRenderer": {
                    "pollQuestion": {"runs": [{"text": "A or B?"}]},
                    "thumbnail": {
                      "thumbnails": [
                        {"url": "https://yt3.ggpht.com/image10", "width": 32},
                        {"url": "https://yt3.ggpht.com/image10", "width": 64}
                      ]
                    },
                    "metadataText": {
                      "runs": [
                        {"text": "@channel4"},
                        {"text": " • "},
                        {"text": "20 min ago"},
                        {"text": " • "},
                        {"text": "1,972 votes"}
                      ]
                    },
                    "liveChatPollType": "LIVE_CHAT_POLL_TYPE_CREATOR"
                  }
                }
              }
            }
          }
        }
        """;

    /// <summary>The poll closes.</summary>
    public const string Closed = """
        {"closeLiveChatActionPanelAction": {"targetPanelId": "token-14"}}
        """;

    /// <summary>A poll with votes.</summary>
    public const string Updated = """
        {
          "updateLiveChatPollAction": {
            "pollToUpdate": {
              "pollRenderer": {
                "choices": [
                  {"text": {"runs": [{"text": "yes"}]}, "selected": false, "voteRatio": 0.908861517906189},
                  {"text": {"runs": [{"text": "ok"}]}, "selected": false, "voteRatio": 0.09113851189613342}
                ],
                "liveChatPollId": "token-27",
                "header": {
                  "pollHeaderRenderer": {
                    "pollQuestion": {"runs": [{"text": "like and turn on notifications"}]},
                    "thumbnail": {
                      "thumbnails": [
                        {"url": "https://yt3.ggpht.com/image37", "width": 32},
                        {"url": "https://yt3.ggpht.com/image37", "width": 64}
                      ]
                    },
                    "metadataText": {
                      "runs": [
                        {"text": "@viewer12"},
                        {"text": " • "},
                        {"text": "12h ago"},
                        {"text": " • "},
                        {"text": "13,869 votes"}
                      ]
                    },
                    "liveChatPollType": "LIVE_CHAT_POLL_TYPE_CREATOR"
                  }
                }
              }
            }
          }
        }
        """;

    /// <summary>A poll that opens, with emoji in its choices.</summary>
    public const string OpenedWithImages = """
        {
          "showLiveChatActionPanelAction": {
            "panelToShow": {
              "liveChatActionPanelRenderer": {
                "contents": {
                  "pollRenderer": {
                    "choices": [
                      {"text": {"runs": [{"text": "yes"}]}, "selected": false},
                      {"text": {"runs": [{"text": "ok"}]}, "selected": false}
                    ],
                    "liveChatPollId": "token-27",
                    "header": {
                      "pollHeaderRenderer": {
                        "pollQuestion": {"runs": [{"text": "like and turn on notifications"}]},
                        "thumbnail": {
                          "thumbnails": [
                            {"url": "https://yt3.ggpht.com/image37", "width": 32},
                            {"url": "https://yt3.ggpht.com/image37", "width": 64}
                          ]
                        },
                        "metadataText": {
                          "runs": [
                            {"text": "@viewer12"},
                            {"text": " • "},
                            {"text": "12h ago"},
                            {"text": " • "},
                            {"text": "13,869 votes"}
                          ]
                        },
                        "liveChatPollType": "LIVE_CHAT_POLL_TYPE_CREATOR"
                      }
                    }
                  }
                },
                "id": "token-27"
              }
            }
          }
        }
        """;
}
