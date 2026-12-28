# YTLiveChat

[![NuGet](https://img.shields.io/nuget/v/Agash.YTLiveChat.svg)](https://www.nuget.org/packages/Agash.YTLiveChat/)
[![NuGet downloads](https://img.shields.io/nuget/dt/Agash.YTLiveChat.svg)](https://www.nuget.org/packages/Agash.YTLiveChat/)
[![Build](https://github.com/Agash/YTLiveChat/actions/workflows/publish.yml/badge.svg)](https://github.com/Agash/YTLiveChat/actions/workflows/publish.yml)
[![License](https://img.shields.io/github/license/Agash/YTLiveChat.svg)](LICENSE.txt)

Reads the live chat of YouTube streams in .NET without a sign-in, an API key or a quota: messages, Super Chats,
memberships, gifts, polls, banners and moderation, the chat replay of past streams, and what a stream and its channel
are. It uses the requests of YouTube's own web page. It works with Native AOT and trimming, and runs on .NET 10,
.NET 11 and .NET Standard 2.1 (Unity).

```bash
dotnet add package Agash.YTLiveChat --prerelease
```

## Read a chat

A source is a channel's handle or id, a video's id, or a link to any of them.

```csharp
using YTLiveChat;

await using YTLiveChatClient client = new();

await foreach (ChatItem item in client.StreamChatItemsAsync(LiveChatSource.Parse("@LofiGirl"), cancellationToken))
{
    Console.WriteLine($"{item.Author.Name}: {item.Message.ToPlainText()}");
}
```

The loop ends with the stream. When the chat cannot be opened or keeps failing, it throws a `LiveChatException`, whose
`Failure` says why: no stream, a stream that is over or for members, a chat that is turned off, and so on.

For everything else a chat has, subscribe to events and start the client:

```csharp
client.ChatReceived += (_, e) => Show(e.ChatItem);
client.GiftReceived += (_, e) => Show(e.Gift);
client.PollUpdated += (_, e) => Show(e.Poll);
client.ChatStopped += (_, e) => Console.WriteLine(e.Error?.Message ?? $"{e.Reason}");

client.Start(LiveChatSource.FromHandle("@LofiGirl"));
```

A client reads one chat. Starting another stops the first; `StopAsync` waits until its last events are out.

## What a message has

`ChatItem.Message` is a list of `TextPart` and `EmojiPart`; `ToPlainText` joins them. A text part has its formatting,
and the address a link leads to. An emoji of a channel has its image.

- `Superchat`: the amount as written, its value and ISO 4217 currency, the colors, and the sticker of a Super Sticker
- `MembershipDetails`: a new member, an upgrade, a milestone, memberships given and received, with level, months,
  count and giver
- `Author`: name, channel id, picture, badge, and whether it is the owner, a moderator, a member or verified
- `ViewerLeaderboardRank`: the place in the channel's ranking
- `IsTicker`: the entry is from the ticker above the chat, which repeats messages that are in the chat too

## Events

| Event | When |
|---|---|
| `ChatReceived` | A message, Super Chat, Super Sticker or membership |
| `ChatItemDeleted`, `ChatItemsDeletedByAuthor`, `ChatItemReplaced` | Moderation |
| `GiftReceived`, `GiftComboUpdated` | A gift paid with Jewels, and each further time it is sent |
| `PollUpdated`, `PollClosed` | A poll opens, gets votes and closes |
| `BannerAdded`, `BannerRemoved` | A pinned message, a raid, a redirect, a chat summary or a call for questions |
| `EngagementMessageReceived`, `ChatModeChanged` | YouTube's notices, and who may write |
| `CreatorGoalReceived`, `ReactionsReceived`, `ReplyCountReceived` | Goals, reactions, replies to a Super Chat |
| `StreamMetadataUpdated` | Viewers, likes, title, description and date; read only while the event has a subscriber |
| `LivestreamStarted`, `LivestreamEnded` | The stream goes live and ends |
| `WaitingForLivestream`, `LivestreamInaccessible` | A followed channel has no stream, or one that cannot be read |
| `InitialPageLoaded`, `ChatStopped` | The chat was opened, and is no longer read |
| `ErrorOccurred`, `ChatRecovered` | A request failed and will be repeated, and the chat is read again |
| `RawActionReceived`, `EntityMutationReceived` | Everything as YouTube sent it, for what has no type yet |

A gift names its key (`gold_coin`), which is the same in every language. YouTube tells its price in Jewels only for a
gift that was sent several times.

## Follow a channel

```csharp
YTLiveChatOptions options = new()
{
    FollowChannel = true,           // wait for the next stream when one ends
    OnlyBroadcastingStreams = true, // pass over waiting rooms and permanent free chat rooms
    IgnoredVideoIds = ["abcdefghijk"],
};
await using YTLiveChatClient client = new(options);
```

Without `OnlyBroadcastingStreams` the client also opens the waiting room of a scheduled stream. `LivestreamStarted`
follows once the stream is live. When another stream of the channel goes live meanwhile, the client moves there.

## Streams and channels

```csharp
// Title, state, viewers, views, likes, start and end, category, tags; and why a chat could not be read
StreamDetails? details = await client.GetStreamDetailsAsync(LiveChatSource.FromHandle("@LofiGirl"));

// Viewers, likes, title and date of a video in one small request
StreamMetadataItem metadata = await client.GetStreamMetadataAsync("4t4AQ15yj1M");

// What is live, scheduled and past
IReadOnlyList<StreamInfo> streams = await client.GetStreamsAsync(LiveChatSource.FromHandle("@LofiGirl"));

// Name, description, pictures, subscribers, videos, and whether it has memberships
ChannelInfo? channel = await client.GetChannelInfoAsync(LiveChatSource.FromHandle("@LofiGirl"));
```

Numbers are as exact as YouTube shows them to everyone: likes and viewers of a stream are exact, subscribers are
rounded. The levels of a channel's membership are shown only to people who are signed in.

## Chat replays

```csharp
await foreach (ReplayChatItem item in client.StreamChatReplayAsync("9vqIZADqR7Y", from: TimeSpan.FromHours(1)))
{
    Console.WriteLine($"{item.VideoOffset}: {item.ChatItem?.Message.ToPlainText()}");
}
```

## Dependency injection

```bash
dotnet add package Agash.YTLiveChat.DependencyInjection --prerelease
```

```csharp
services.AddYTLiveChatClient(options => options.FollowChannel = true);
```

Each `IYTLiveChatClient` resolved is a client of its own. `AddYTLiveChatClient` returns the `IHttpClientBuilder`, for a
proxy or a handler of your own.

## Requests

A busy chat is read once a second, a quiet one less and less often, down to every five seconds (`RequestInterval`,
`IdleRequestInterval`). Failed requests are repeated with growing waits, and `RateLimitedException` tells when YouTube
limits the address. YouTube shows less to the addresses of data centers: chats work there, while likes and views can be
missing.

This is not an official API, and YouTube changes it without notice. When something is missing, please
[open an issue](https://github.com/Agash/YTLiveChat/issues); the raw action from `RawActionLogPath` helps most.

## Try it

```bash
dotnet run --project samples/YTLiveChat.Sample -- @LofiGirl
```

`dotnet run --project tools/YTLiveChat.Tools -- check` checks the whole library against YouTube as it is now.

## Thanks

- [WolfwithSword](https://github.com/WolfwithSword) for testing and feedback
- [neris](https://github.com/neris) for finding the video's id on pages served as a sign-in check
  ([#87](https://github.com/Agash/YTLiveChat/pull/87))

## License

[MIT](LICENSE.txt)
