namespace HotelRoomManager.UI;

/// <summary>
/// One entry of a drop-down list: the value the program works with and the text the user sees.
/// It is generic, so the same class serves lists of statuses, priorities and housekeepers.
/// </summary>
public class Option<T>
{
    public T Value { get; }

    public string Label { get; }

    public Option(T value, string label)
    {
        Value = value;
        Label = label;
    }

    /// <summary>A ComboBox shows the result of ToString().</summary>
    public override string ToString()
    {
        return Label;
    }
}
