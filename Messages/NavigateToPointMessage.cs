using CommunityToolkit.Mvvm.Messaging.Messages;

namespace GeologyMappingLite.Messages;

public class NavigateToPointMessage : ValueChangedMessage<NavigateToPointMessage.NavigateTarget>
{
    public NavigateToPointMessage(NavigateTarget target) : base(target) { }

    public class NavigateTarget
    {
        public double Latitude { get; init; }
        public double Longitude { get; init; }
        public string? PointName { get; init; }
        public double Scale { get; init; } = 5000;
        /// <summary>
        /// 是否自动切换到地图 Tab（从统计页/管理页跳转时设为 true）
        /// </summary>
        public bool SwitchTab { get; init; }
    }
}
