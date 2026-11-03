using System.Reflection;

namespace HotelRoomManager.Model;

/// <summary>The text shown to the user for an enum value, for example [Label("Needs cleaning")].</summary>
[AttributeUsage(AttributeTargets.Field)]
public class LabelAttribute : Attribute
{
    public string Text { get; }

    public LabelAttribute(string text)
    {
        Text = text;
    }
}

public static class EnumLabels
{
    /// <summary>Reads the [Label] text of an enum value using reflection. Works for every enum type.</summary>
    public static string Get<TEnum>(TEnum value) where TEnum : struct, Enum
    {
        FieldInfo? field = typeof(TEnum).GetField(value.ToString());
        LabelAttribute? label = field?.GetCustomAttribute<LabelAttribute>();

        return label == null ? value.ToString() : label.Text;
    }
}
