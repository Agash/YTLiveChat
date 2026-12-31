# Changelog

## Unreleased

### Added
- `LivestreamStartedEventArgs.StartedAt`: when the stream went live, also for a chat opened during the stream.

## 5.0.0-dev2

The library is rebuilt around typed models of what YouTube sends. The names changed; what the events tell is the same
or more.

### What to change

| Before | Now |
|---|---|
| `using YTLiveChat.Contracts...`, `YTLiveChat.Services` | `using YTLiveChat;` and `using YTLiveChat.Events;` |
| `IYTLiveChat`, `YTLiveChat`, `YTHttpClient` | `IYTLiveChatClient`, `YTLiveChatClient` (creates its own connections, or takes an `HttpClient`) |
| `Start(handle, channelId, liveId, overwrite)` | `Start(LiveChatSource)`: `FromHandle`, `FromChannelId`, `FromVideoId`, or `Parse` for any of them and for links. A chat that is being read is stopped first |
| `Stop()` | The same, or `StopAsync()`, which waits for the last events |
| `AddYTLiveChat(configuration)` | `AddYTLiveChatClient(options => ...)`; it returns an `IHttpClientBuilder` |
| `RequestFrequency`, `IdleRequestFrequency`, `LiveCheckFrequency` (milliseconds) | `RequestInterval`, `IdleRequestInterval`, `LiveCheckInterval` (`TimeSpan`) |
| `EnableContinuousLivestreamMonitor` | `FollowChannel` |
| `RequireActiveBroadcastForAutoDetectedStream` | `OnlyBroadcastingStreams` |
| `IgnoredAutoDetectedLiveIds` | `IgnoredVideoIds` |
| `DebugLogReceivedJsonItems`, `DebugLogFilePath` | `RawActionLogPath`: one JSON object per line |
| `LiveId` | `VideoId` |
| `ChatStoppedEventArgs.Reason` (text) | `Reason` (`ChatStopReason`) and `Error` |
| `ErrorOccurredEventArgs.GetException()` | `Error` |
| Comparing the texts of exceptions | `LiveChatException.Failure` (`LiveChatFailure`) |
| `CrossChannelRedirectBannerItem` with `RedirectType` | `RedirectBannerItem` and `RaidBannerItem` |
| Banner fields copied from a pinned message | `PinnedMessageBannerItem.Item`, the whole `ChatItem` |
| `MessagePart[]` | `IReadOnlyList<MessagePart>`; `ToPlainText()` joins one |

### Added
- `GetStreamDetailsAsync`: a stream's title, state, viewers, views, likes, start and end, category and tags, and why its
  chat could not be read.
- `GetStreamMetadataAsync`: viewers, likes, title and date of a video in one small request.
- `ChannelInfo.HasMemberships`.
- `TextPart.Url`: where a link in a message leads. YouTube shortens long addresses in the text.
- `CallForQuestionsBannerItem`.
- `ReactionBucket.Reactions`: how often each emoji was sent.
- `ChatStopped` and `LivestreamEnded` are also raised when the caller stops, and say why.

### Fixed
- Starting a client again while the first chat still ended cleared the state of the second.
- `ReactionsReceived` reads stretches of time that have reactions. YouTube sends their intensity as a fraction.
- One action the library cannot read no longer costs the rest of the answer.
- A channel that is live with two streams at once: the one being read stays, also when the chat had to be opened again.
- A waiting room does not count as live on addresses YouTube shows its sign-in check.
- On such an address an uploaded video and a stream that is over are told apart from one that needs a sign-in.
- A milestone without a message no longer repeats the level as its message.
- The level of a membership is read in every language, and keeps an exclamation mark of its own.
- "5 2434" in a text is not read as 52434.
- Channel pages in the form of December 2026, which puts subscribers and videos into one text.
- Pages that carry their data in an element of its own (`yt-initial-data`), which YouTube serves now and then since
  December 2026. Earlier versions find no stream on them.
- On .NET Standard, requests are cancelled when the caller cancels.

### Removed
- .NET 8 and .NET Standard 2.0. .NET Standard 2.1 stays for Unity.

## 5.0.0-dev1

### Breaking
- The chat is read in YouTube's "Live chat" view (every message) by default. The watch page hands out the
  "Top chat" continuation, which hides messages YouTube considers potential spam, and earlier versions read that
  one; `YTLiveChatOptions.ChatView` (`ChatView.AllMessages`, `ChatView.TopChat`) chooses.
- `CreatorGoalItem` is rebuilt on the goal entity YouTube sends in the chat's entity updates
  (`frameworkUpdates` → `creatorGoalEntity`), which carries the real progress: `GoalId`, `State`
  (`CreatorGoalState`), `CurrentCount`, `TargetCount`, `EndsAt`, `Description`, `TargetText`, `IsXpGoal`.
  `Id`, `GoalType`, `ProgressLabel` and `AccessibilityLabel` (read from the ticker chip's localized labels) are
  removed, and `Parser.ToCreatorGoalItem` with them. `CreatorGoalReceived` now fires on every goal update (start,
  each contribution, end) rather than per ticker chip.
- `IYTLiveChat` gains `StreamChatReplayAsync`, `GetChannelInfoAsync`, `ReactionsReceived`, `ReplyCountReceived`, `ChatModeChanged`, `StreamMetadataUpdated`,
  `ChatRecovered`, `WaitingForLivestream` and `EntityMutationReceived`; custom implementations of the interface
  must add them.

- `YTHttpClient.GetLiveChatAsync` throws what went wrong (`HttpRequestException`, `JsonException`) instead of
  returning null; `ErrorOccurred` carries that error.

### Added
- `RateLimitedException` (an `HttpRequestException`): YouTube limits this address (429), with the time it names in
  `RetryAfter`. The chat and the monitor wait 30 seconds and more before they ask again.
- `GiftItem.GiftKey`: the Jewels gift's key from its image file (`gold_coin`, `heart`, `sparkles`), the same in
  every interface language; and `GiftItem.ComboCount` for a gift sent several times in a row.
- `GiftComboUpdated` (`GiftComboUpdatedEventArgs`): each further tap on a Jewels gift's Combo button, with the
  combo's new total. YouTube posts one chat message per combo and only raises the count on the gift's popup.
- `GiftItem.BackgroundColors`: the gradient of a pinned Jewels gift's card.
- `GiftItem.AuthorChannelId` (from the gift's popup or its place in the ticker), `GiftItem.TickerDuration` (how long YouTube pins the gift,
  which grows with its price) and `GiftItem.ShowsOverChat` (the gift plays an animation over chat).
- `StreamChatReplayAsync` (`ReplayChatItem`): a past stream's chat replay, from the start or from a point in the
  video, without sign-in: messages, Super Chats, stickers, memberships, gift memberships and Jewels gifts, each with
  its place in the video and the time it was sent. Reads the "Live chat replay" view (every message) unless
  `ChatView.TopChat` is set.
- `GetChannelInfoAsync` (`ChannelInfo`): a channel's profile without sign-in: id, handle, name, description,
  avatar, banner, subscriber and video counts (as YouTube rounds them), badges and link.
- `Superchat.ReplyCountEntityKey` and `ReplyCountReceived` (`ReplyCountItem`): how many viewers replied to a Super
  Chat, matched to it by entity key.
- `StreamMetadataUpdated`: what the watch page shows around the stream as YouTube updates it (`updated_metadata`):
  viewers (or people waiting), total views once ended, likes, title, description and the date line, read beside the
  chat at YouTube's own pace and only while subscribed. No sign-in, no API quota.
- `ChatModeChanged`: the chat's mode changed (subscribers-only, live commentary, open again), with the mode read
  from the notice's icon (`ChatModeChangeItem`, `ChatMode`).
- `PollClosedEventArgs.FinalPoll`: the poll's last state (question, choices, vote ratios) when it closed.
- `EntityMutationReceived`: every entity update of a chat response, raw (`EntityMutation`), so state the library
  does not type yet (poll state, Super Chat reply counts, the viewer leaderboard) is available.
- `ChatRecovered`: the chat is read again after failed polls, the counterpart of `ErrorOccurred`; and
  `ChatStoppedEventArgs.Error`: the error that stopped the chat, null when it ended normally.
- `WaitingForLivestream`: in continuous monitor mode, the channel was read and has no stream to follow yet.
- `ReactionsReceived`: the reactions viewers send, per stretch of time (`ReactionsItem`, `ReactionBucket`).

### Changed
- In continuous monitor mode, a session that follows a scheduled stream or a permanent free chat room moves to
  another stream of the channel once that one is live.
- Continuous monitor mode is supported: `EnableContinuousLivestreamMonitor`,
  `RequireActiveBroadcastForAutoDetectedStream`, `IgnoredAutoDetectedLiveIds` and `LivestreamInaccessible` are no
  longer marked `[Obsolete]`.
- Jewels gifts are read in YouTube's current shape. A single gift reads "sent Heart" and names no price, so
  `GiftItemName` comes from the gift image's description and `JewelAmount` is set only for a combo, which states the
  total ("comboed x2 Gold coin for 20 Jewels"). Earlier versions expected "sent Gold coin for 10 Jewels" and left both
  empty for every gift.
- YouTube's own texts are requested in English (`hl=en`). Without it YouTube answered in the language of the
  request's location, and membership types, tiers, milestone months, gift counts and gifters are read out of those
  texts. The numbers and handles are also read from the runs YouTube keeps them in, which hold in every language;
  applications show these events in their own language from the parsed values.
- `LivestreamStarted` fires when a stream is broadcasting, not when its chat page loads: a scheduled
  stream's waiting room is checked every `LiveCheckFrequency` until its watch page reports it live.
  `LivestreamEnded` fires only for a stream that started. Both events and `LiveCheckFrequency` apply to
  every session and are no longer marked `[Obsolete]`.
- A quiet chat is polled less often: each poll that brings nothing stretches the wait by half, up to the new
  `IdleRequestFrequency` (5 seconds by default, never past YouTube's own timeout), and the first poll that brings
  anything goes back to `RequestFrequency`.
- Timing goes through a `TimeProvider` (constructor parameter, resolved from DI when registered).
- net9.0 is no longer a target.

### Fixed
- Continuous monitoring keeps watching a channel after a lost connection, a timeout or a limited address; one such
  failure ended it.
- A chat request that times out is retried; it ended the chat.
- `StreamChatItemsAsync` and `StreamRawActionsAsync` survive a failed poll. The first error ended the sequence, so the
  built-in retries never applied to it; now only the error that stops the chat is thrown.
- The live ID is found on a watch page YouTube serves as a sign-in check (seen from datacenter IPs): when the
  canonical link is missing it comes from the page's own video endpoint
  (`ytInitialData.currentVideoEndpoint.watchEndpoint.videoId`). Thanks to @neris (#87).
- `LivestreamStarted` fires from datacenter IPs when a followed waiting room goes live: YouTube refuses the player
  request then, and the stream's metadata answers instead.
- A stream with chat turned off is reported as `chat-disabled` from datacenter IPs as well, where it was
  `login-required`.

## 4.2.3 and earlier

### Changed
- `Superchat.Currency` is nullable and always an ISO 4217 code: a bare "$" is USD and "¥" is JPY, and an
  amount whose currency the parser does not recognize reports null. There is no USD fallback.

### Added (response model — internal)
- `liveChatPaidStickerRenderer` now models `headerOverlayImage`, `lowerBumper`, and
  `pdgPurchasedNoveltyLoggingDirectives` — decorative fields for YouTube's "1st purchase novelty"
  celebration feature (~4% of paid stickers). These fields are parsed by the response model but not
  surfaced in contract types; they do not affect `ChatItem` or `Superchat` output.

### Added (formatting API)
- `TextPart` now carries `Bold`, `Italics`, and `IsDeemphasized` flags populated via `ToMessagePart()`.
  `ToMessagePart()` is the single point of change for rich-text rendering support going forward.
- `EngagementItem.Message` is `MessagePart[]` (consistent with `ChatItem.Message`).
- `PollChoice.Text` is `MessagePart[]`. Concatenate `TextPart.Text` values for a plain-text label.
- `PollItem.Question` is `MessagePart[]?`. Concatenate `TextPart.Text` values for a plain-text label.
- `ChatSummaryBannerItem.Summary` is `MessagePart[]`, preserving all runs (bold title, deemphasized
  disclaimer, body text) from the `chatSummary.runs` array.
- `liveChatViewerEngagementMessageRenderer` is deserialized into a typed
  `LiveChatViewerEngagementMessageRenderer` record, enabling proper `Bold`/`Italics`/`IsDeemphasized`
  pass-through for poll result and other engagement messages.

### Added
- `MembershipEventType.Upgraded` — tier-upgrade membership events; detected when `headerSubtext`
  uses the runs shape `["Upgraded membership to ", "{TierName}", "!"]`. Tier name is extracted from
  the second run (same mechanism as `New` events). Confirmed against a real InnerTube capture.

### Added (YouTube Jewels gifting)
- `GiftItem` — new contract model for virtual gifts sent via YouTube Jewels
  (`giftMessageViewModel` in `addChatItemAction`). Fields: `Id`, `AuthorHandle`
  (trimmed @handle), `Text` (pre-formatted, e.g. `"sent Gold coin for 10 Jewels"`),
  `GiftImageName` (client symbol e.g. `"GIFT"`), `GiftImageColor` (hex ARGB e.g. `"FF0000"`).
- `IYTLiveChat.GiftReceived` event + `GiftReceivedEventArgs` — fires whenever a viewer
  sends a virtual gift; distinct from gift memberships
  (`liveChatSponsorshipsGiftPurchaseAnnouncementRenderer`).
- `Parser.ToGiftItem()` extension method maps `giftMessageViewModel` to `GiftItem`.
  The `giftMessageViewModel` items do not produce a `ChatItem`; subscribe to
  `GiftReceived` to observe them.
- `GiftMessageViewModel`, `ViewModelStyledText`, `ViewModelStyleRun`,
  `ViewModelClientResourceImage`, `ViewModelClientResourceSource`,
  `ViewModelClientResource` — internal response model records for the new gift
  view-model renderer.

### Added (text rendering)
- `TextPart.TextColor` (`string?`) — per-run ARGB text color as a 6-digit uppercase hex string
  (e.g. `"FFFFFF"`), or `null` when absent. Populated by `ToMessagePart()` from the InnerTube
  `textColor` field. Currently observed on `liveChatBannerRedirectRenderer` message runs
  (e.g. white body text, blue hyperlink text). `null` on all regular chat runs.

### Added (poll)
- `PollItem.PollType` — the InnerTube poll type string (e.g. `"LIVE_CHAT_POLL_TYPE_CREATOR"`), surfaced from `liveChatPollType` in the poll header renderer. Null when absent.

### Added (recent)
- `Author.ChannelHandle` — the author's `@handle`, populated for ticker bar items where YouTube includes it directly in the outer ticker renderer (`liveChatTickerPaidMessageItemRenderer.authorUsername`). Parser also falls back to `authorPhoto.accessibility.accessibilityData.label` which carries the same value on all observed ticker paid-message items.
- `ChatItem.ViewerLeaderboardRank` — leaderboard rank extracted from `leaderboardBadge.buttonViewModel.title` (e.g. `"#1"`) on paid messages. Previously unmodeled.
- `ThumbnailList.Accessibility` (internal response model) — the optional `accessibility` container present on `authorPhoto` objects in ticker outer item renderers; `accessibilityData.label` carries the author's `@handle` as a secondary source.
- `LiveChatMembershipItemRenderer.Empty` (internal response model) — boolean flag YouTube sets `true` (~3.7% of observed instances) on milestone membership items that carry no message body. Parser produces an empty `Message` array for these naturally.
- Expanded ticker outer item renderer models with all observed fields:
  - `LiveChatTickerPaidMessageItemRenderer`: `AuthorExternalChannelId`, `AuthorPhoto`, `AuthorUsername`, `StartBackgroundColor`, `EndBackgroundColor`, `AmountTextColor`, `DurationSec`, `FullDurationSec`, `TrackingParams`.
  - `LiveChatTickerSponsorItemRenderer`: `AuthorExternalChannelId`, `SponsorPhoto`, `DetailText`, `DetailTextColor`, `DetailIcon`, `StartBackgroundColor`, `EndBackgroundColor`, `DurationSec`, `FullDurationSec`, `TrackingParams`.
  - `LiveChatTickerPaidStickerItemRenderer`: `AuthorExternalChannelId`, `AuthorPhoto`, `TickerThumbnails`, `StartBackgroundColor`, `EndBackgroundColor`, `DurationSec`, `FullDurationSec`, `TrackingParams`.
- Parser now back-fills `Author.ChannelId` and `Author.Thumbnail` from the outer ticker item renderer when the nested `showLiveChatItemEndpoint` renderer omits them.
- Added `watch` subcommand to `YTLiveChat.Tools` for live capture of unknown and unrecognized events to a JSONL file.
- Added `analyze` subcommand to `YTLiveChat.Tools` for field-level baseline diffing against the C# response model.

### Renamed (internal response models)
- `AuthorPhoto` response record renamed to `ThumbnailList` — the `{ thumbnails: [...] }` container structure is reused for author photos, sticker images, poll header thumbnails, and ticker bar thumbnails; the new name reflects this generic role. Only affects `YTLiveChat.Models.Response` (internal namespace).

### Breaking Changes
- `MembershipDetails.LevelName` is now treated as membership tier information when available (for example from welcome subtext runs), instead of reflecting badge tenure labels.
- New-member membership events now preserve welcome message runs in `ChatItem.Message` (`Welcome to {tier}!`) where available. Consumers previously assuming empty message arrays for new-member events must adjust.
- IMPORTANT: See ChatItem.IsTicker information below.

### Added
- Added raw action surface: `IYTLiveChat.RawActionReceived` with `RawActionReceivedEventArgs.RawAction` and optional `ParsedChatItem` mapping.
- Added `ChatItem.ViewerLeaderboardRank` extraction for YouTube points leaderboard rank tags (for example `#1`, `#2`, `#3`).
- Added `MembershipDetails.MembershipBadgeLabel` to preserve badge/tenure text separately from tier name.
- Added `ChatItem.IsTicker` to indicate events sourced from `addLiveChatTickerItemAction`.
- Added ticker event parsing support:
  - `liveChatTickerPaidMessageItemRenderer` -> parsed super chat item.
  - `liveChatTickerSponsorItemRenderer` -> parsed membership item.
  IMPORTANT: These appear twice, once as ticker and once as message if captured while the event happens, disregard ChatItem.IsTicker=true values to dedupe if counting/collecting donations.
- Added async stream helpers:
  - `IYTLiveChat.StreamChatItemsAsync(...)`
  - `IYTLiveChat.StreamRawActionsAsync(...)`
- Added lightweight log analysis utility project (`YTLiveChat.Tools`) to inspect action/renderer distributions in captured logs.
- Added continuous livestream monitor mode (BETA/UNSUPPORTED):
  - `YTLiveChatOptions.EnableContinuousLivestreamMonitor`
  - `YTLiveChatOptions.LiveCheckFrequency`
  - lifecycle events `LivestreamStarted` and `LivestreamEnded`
- Example console app upgraded into a one-line colorized TUI view with UTF-8 output, rank tags, membership/superchat tags, raw unsupported action hints, emoji and badge display.

### Changed
- Unified currency parsing in dedicated `CurrencyParser` helper using CLDR-style symbols plus closure-style fallback mappings and ISO fallback handling.
- Expanded currency parsing coverage for more YouTube formats (including prefixed dollar forms and additional ISO code passthrough behavior).
- Debug raw JSON capture now writes a valid JSON array file structure (instead of loose pretty-printed objects), suitable for downstream tooling.
- Service response handling now maps parsed items to source action indices and can emit both parsed events and raw action events from one response pass.
- Added CI workflow matrix for `net8.0` and `net10.0` test runs and repository-wide build analysis settings via `Directory.Build.props`.


### Notes
- Continuous livestream monitor mode is currently BETA/UNSUPPORTED. It may change or break at any time and is intentionally not covered by semver stability guarantees until promoted from beta.
