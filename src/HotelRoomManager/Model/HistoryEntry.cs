namespace HotelRoomManager.Model;

/// <summary>One recorded operation on a room. Entries are only ever added, by the room itself.</summary>
public class HistoryEntry
{
    public int Id { get; private set; }

    public Room Room { get; private set; } = null!;

    /// <summary>Who did it.</summary>
    public Employee Employee { get; private set; } = null!;

    public OperationType Operation { get; private set; }

    public string Details { get; private set; } = "";

    public DateTime Time { get; private set; }

    internal HistoryEntry(Room room, Employee employee, OperationType operation, string details, DateTime time)
    {
        Room = room;
        Employee = employee;
        Operation = operation;
        Details = details;
        Time = time;
    }

    /// <summary>Used only by Entity Framework.</summary>
    private HistoryEntry()
    {
    }
}
