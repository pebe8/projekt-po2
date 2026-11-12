namespace HotelRoomManager.Model;

/// <summary>
/// One attempt at cleaning a room, from the moment the room needs it until an inspector has
/// judged the result. A rejected attempt is closed and followed by a new re-cleaning task.
/// The methods that change a task are internal: they are called by <see cref="Room"/> and
/// <see cref="WorkQueue"/>, which check the rules first.
/// </summary>
public class CleaningTask : IComparable<CleaningTask>
{
    public int Id { get; private set; }

    public Room Room { get; private set; } = null!;

    public TaskPriority Priority { get; private set; }

    /// <summary>True when this attempt repeats a cleaning that failed inspection.</summary>
    public bool IsRework { get; private set; }

    /// <summary>What the inspector asked to be put right; set on re-cleaning tasks only.</summary>
    public string? ReworkReason { get; private set; }

    /// <summary>Who cleans the room, or null while nobody is assigned.</summary>
    public Housekeeper? Housekeeper { get; private set; }

    /// <summary>The place among the housekeeper's waiting tasks (1 = first); null when not waiting in a queue.</summary>
    public int? QueuePosition { get; private set; }

    /// <summary>How long this attempt is expected to take; stored in the database as minutes.</summary>
    public int EstimateMinutes { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime? StartedAt { get; private set; }

    /// <summary>When the housekeeper finished; from this moment the room waits for inspection.</summary>
    public DateTime? FinishedAt { get; private set; }

    /// <summary>When the inspector approved or rejected the cleaning.</summary>
    public DateTime? ClosedAt { get; private set; }

    public Inspection? Inspection { get; private set; }

    public Workload Estimate => new Workload(EstimateMinutes);

    public bool IsOpen => ClosedAt == null;

    /// <summary>Not started yet.</summary>
    public bool IsWaiting => StartedAt == null;

    public bool IsInProgress => StartedAt != null && FinishedAt == null;

    /// <summary>The first cleaning after a guest has checked out.</summary>
    internal CleaningTask(Room room, DateTime createdAt)
    {
        Room = room;
        Priority = TaskPriority.Standard;
        EstimateMinutes = CleaningNorms.For(room.Type).Minutes;
        CreatedAt = createdAt;
    }

    /// <summary>The follow-up to a rejected attempt: same housekeeper, same priority, shorter norm.</summary>
    internal CleaningTask(CleaningTask rejected, string reworkReason, DateTime createdAt)
    {
        Room = rejected.Room;
        Priority = rejected.Priority;
        Housekeeper = rejected.Housekeeper;
        IsRework = true;
        ReworkReason = reworkReason;
        EstimateMinutes = CleaningNorms.ForRework(rejected.Room.Type).Minutes;
        CreatedAt = createdAt;
    }

    /// <summary>Used only by Entity Framework.</summary>
    private CleaningTask()
    {
    }

    /// <summary>Work still to do on this task at the given moment.</summary>
    public Workload Remaining(DateTime now)
    {
        if (IsWaiting)
        {
            return Estimate;
        }

        if (IsInProgress)
        {
            int minutesWorked = Math.Max(0, (int)(now - StartedAt!.Value).TotalMinutes);
            return Estimate - new Workload(minutesWorked);
        }

        return Workload.Zero;
    }

    /// <summary>
    /// The hotel's order of work: re-cleaning first, then the higher priority, then the earlier
    /// planned check-in (rooms without one last), then the older task.
    /// A negative result means this task should be done before the other one.
    /// </summary>
    public int CompareTo(CleaningTask? other)
    {
        if (other == null)
        {
            return 1;
        }

        int result = other.IsRework.CompareTo(IsRework);
        if (result == 0)
        {
            result = other.Priority.CompareTo(Priority);
        }

        if (result == 0)
        {
            DateTime deadline = Room.PlannedCheckInAt ?? DateTime.MaxValue;
            DateTime otherDeadline = other.Room.PlannedCheckInAt ?? DateTime.MaxValue;
            result = deadline.CompareTo(otherDeadline);
        }

        if (result == 0)
        {
            result = CreatedAt.CompareTo(other.CreatedAt);
        }

        if (result == 0)
        {
            result = Room.Number.CompareTo(other.Room.Number);
        }

        return result;
    }

    /// <summary>Assigns the task to a housekeeper, or to nobody (null).</summary>
    internal void AssignTo(Housekeeper? housekeeper)
    {
        Housekeeper = housekeeper;
        QueuePosition = null;
    }

    internal void SetPriority(TaskPriority priority)
    {
        Priority = priority;
    }

    internal void SetQueuePosition(int position)
    {
        QueuePosition = position;
    }

    internal void MarkStarted(DateTime now)
    {
        StartedAt = now;
        QueuePosition = null;
    }

    internal void MarkFinished(DateTime now)
    {
        FinishedAt = now;
    }

    internal void Close(Inspection inspection, DateTime now)
    {
        Inspection = inspection;
        ClosedAt = now;
    }
}
