namespace YTLiveChat.Wire;

/// <summary>A widget shown with a Jewels gift: its popup, or its animation over chat.</summary>
internal sealed record WidgetAction
{
    public WidgetContainer? WidgetRenderer { get; init; }

    public WidgetContainer? CompanionWidgetRenderer { get; init; }
}
