using System.Windows.Media;
using HotelRoomManager.Model;

namespace HotelRoomManager.UI;

/// <summary>A small coloured label that shows a room status or a priority in a table.</summary>
public class Badge
{
    public string Text { get; }

    public Brush Background { get; }

    public Brush Foreground { get; }

    private Badge(string text, string background, string foreground)
    {
        Text = text;
        Background = (Brush)new BrushConverter().ConvertFromString(background)!;
        Foreground = (Brush)new BrushConverter().ConvertFromString(foreground)!;
    }

    public static Badge For(RoomStatus status)
    {
        string text = EnumLabels.Get(status);

        switch (status)
        {
            case RoomStatus.Dirty: return new Badge(text, "#FFEDD5", "#9A3412");
            case RoomStatus.Cleaning: return new Badge(text, "#FEF3C7", "#92400E");
            case RoomStatus.AwaitingInspection: return new Badge(text, "#EDE9FE", "#5B21B6");
            case RoomStatus.NeedsRecleaning: return new Badge(text, "#B91C1C", "#FFFFFF");
            case RoomStatus.Ready: return new Badge(text, "#DCFCE7", "#166534");
            default: return new Badge(text, "#E5E7EB", "#374151");
        }
    }

    public static Badge For(TaskPriority priority)
    {
        string text = EnumLabels.Get(priority);

        switch (priority)
        {
            case TaskPriority.Elevated: return new Badge(text, "#DBEAFE", "#1E40AF");
            case TaskPriority.Urgent: return new Badge(text, "#FEE2E2", "#B91C1C");
            default: return new Badge(text, "#F3F4F6", "#4B5563");
        }
    }
}
