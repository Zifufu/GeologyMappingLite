using CommunityToolkit.Mvvm.Messaging.Messages;

namespace GeologyMappingLite.Messages;

public class PolygonEditCompletedMessage : ValueChangedMessage<PolygonEditResult>
{
    public PolygonEditCompletedMessage(PolygonEditResult result) : base(result) { }
}

public class PolygonEditResult
{
    public string Name { get; init; } = string.Empty;
    public string Lithology { get; init; } = string.Empty;
    public string Formation { get; init; } = string.Empty;
    public string FillColor { get; init; } = "#80FF0000";
    public bool IsCancelled { get; init; }
}
