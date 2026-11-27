using HotelRoomManager.Model;
using HotelRoomManager.Services;

namespace HotelRoomManager.UI;

/// <summary>One line of a table of rooms: the values exactly as the columns show them.</summary>
public class RoomRow
{
    public Room Room { get; }

    public int Number { get; }

    public string Type { get; }

    public Badge Status { get; }

    /// <summary>Null when the room has no cleaning in progress, so no priority either.</summary>
    public Badge? Priority { get; }

    public string Housekeeper { get; }

    public string Estimate { get; }

    public DateTime? PlannedCheckIn { get; }

    /// <summary>When the cleaning is expected to start; null when nobody is assigned.</summary>
    public DateTime? CleaningStart { get; }

    /// <summary>When the cleaning is expected to end, or when it actually ended.</summary>
    public DateTime? CleaningEnd { get; }

    public DateTime? FinishedAt { get; }

    /// <summary>"At risk" when the room may not be ready by the planned check-in, otherwise empty.</summary>
    public string Risk { get; }

    /// <summary>"Re-cleaned" for a room that failed an inspection before, otherwise empty.</summary>
    public string Rework { get; }

    public RoomRow(Room room, HotelService service)
    {
        CleaningTask? task = room.OpenTask;
        TaskForecast? forecast = service.GetForecast(room);

        Room = room;
        Number = room.Number;
        Type = EnumLabels.Get(room.Type);
        Status = Badge.For(room.Status);
        Priority = task == null ? null : Badge.For(task.Priority);
        Housekeeper = task?.Housekeeper?.FullName ?? "—";
        Estimate = task == null ? "" : task.Estimate.ToString();
        PlannedCheckIn = room.PlannedCheckInAt;
        CleaningStart = forecast?.Start;
        CleaningEnd = forecast?.End ?? task?.FinishedAt;
        FinishedAt = task?.FinishedAt;
        Risk = service.IsAtRisk(room) ? "At risk" : "";
        Rework = task != null && task.IsRework ? "Re-cleaned" : "";
    }
}

/// <summary>One line of the team table: a housekeeper and how loaded they are.</summary>
public class HousekeeperRow
{
    public Housekeeper Housekeeper { get; }

    public string Name { get; }

    public string NowCleaning { get; }

    public int RoomsAhead { get; }

    public Workload WorkAhead { get; }

    public Workload Capacity { get; }

    /// <summary>Remaining work as a fraction of the daily capacity (1.0 = a full day still ahead).</summary>
    public double Load { get; }

    public int FinishedToday { get; }

    public int AtRisk { get; }

    public HousekeeperRow(Housekeeper housekeeper, HotelService service)
    {
        WorkQueue queue = service.GetQueue(housekeeper);
        DateTime now = DateTime.Now;

        Housekeeper = housekeeper;
        Name = housekeeper.FullName;
        NowCleaning = queue.InProgress == null ? "—" : queue.InProgress.Room.Number.ToString();
        RoomsAhead = queue.Count;
        WorkAhead = queue.Remaining(now);
        Capacity = housekeeper.DailyCapacity;
        Load = WorkAhead / Capacity;
        FinishedToday = service.GetFinishedToday(housekeeper).Count;
        AtRisk = queue.Forecast(now).Count(forecast => forecast.IsAtRisk);
    }
}
