using CommunityToolkit.Mvvm.Messaging.Messages;

namespace GeologyMappingLite.Messages;

public class DataChangedMessage : ValueChangedMessage<string>
{
    public DataChangedMessage(string value) : base(value)
    {
    }
}