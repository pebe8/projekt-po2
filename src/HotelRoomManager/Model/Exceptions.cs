namespace HotelRoomManager.Model;

/// <summary>
/// Base class of the errors the hotel rules can raise. The window catches this type and shows
/// the message to the user instead of crashing.
/// </summary>
public abstract class HotelException : Exception
{
    protected HotelException(string message) : base(message)
    {
    }

    /// <summary>A short heading for the error message; each kind of error gives its own.</summary>
    public abstract string Title { get; }
}

/// <summary>The operation does not fit the current status of the room.</summary>
public class InvalidRoomStateException : HotelException
{
    public InvalidRoomStateException(Room room, string operation)
        : base($"Cannot {operation} room {room.Number}: its status is \"{EnumLabels.Get(room.Status)}\".")
    {
    }

    public override string Title => "Wrong room status";
}

/// <summary>A rule of the hotel was broken, for example a missing justification.</summary>
public class BusinessRuleException : HotelException
{
    public BusinessRuleException(string message) : base(message)
    {
    }

    public override string Title => "Not allowed";
}

/// <summary>The employee tried to work on a room that is not theirs.</summary>
public class AccessDeniedException : HotelException
{
    public AccessDeniedException(string message) : base(message)
    {
    }

    public override string Title => "Access denied";
}
