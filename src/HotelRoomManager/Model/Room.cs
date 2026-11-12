using System.ComponentModel.DataAnnotations.Schema;

namespace HotelRoomManager.Model;

/// <summary>
/// A hotel room and its way from "guest left" to "ready for the next guest".
/// The status can be changed only through the methods below. Each method checks that the
/// operation is allowed, takes the kind of employee who may do it, and writes a history entry.
/// </summary>
public class Room
{
    private readonly List<CleaningTask> tasks = new List<CleaningTask>();
    private readonly List<HistoryEntry> history = new List<HistoryEntry>();

    public int Id { get; private set; }

    public int Number { get; private set; }

    public RoomType Type { get; private set; }

    public RoomStatus Status { get; private set; }

    /// <summary>When the next guest is expected; the room should be ready by then.</summary>
    public DateTime? PlannedCheckInAt { get; private set; }

    public IReadOnlyCollection<CleaningTask> Tasks => tasks;

    public IReadOnlyCollection<HistoryEntry> History => history;

    /// <summary>The cleaning that is not finished and approved yet, or null when there is none.</summary>
    [NotMapped]
    public CleaningTask? OpenTask => tasks.FirstOrDefault(task => task.IsOpen);

    public Room(int number, RoomType type, bool occupied)
    {
        if (number <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(number), "The room number must be positive.");
        }

        Number = number;
        Type = type;
        Status = occupied ? RoomStatus.Occupied : RoomStatus.Ready;
    }

    /// <summary>Used only by Entity Framework.</summary>
    private Room()
    {
    }

    // ----- Reception -----

    public void CheckOutGuest(Receptionist by, DateTime now)
    {
        RequireStatus("check a guest out of", RoomStatus.Occupied);

        tasks.Add(new CleaningTask(this, now));
        Status = RoomStatus.Dirty;
        Record(by, OperationType.GuestCheckedOut, "Guest checked out; the room needs cleaning.", now);
    }

    public void CheckInGuest(Receptionist by, DateTime now)
    {
        RequireStatus("check a guest into", RoomStatus.Ready);

        Status = RoomStatus.Occupied;
        PlannedCheckInAt = null;
        Record(by, OperationType.GuestCheckedIn, "Guest checked in.", now);
    }

    /// <summary>Sets or clears (null) the time the next guest is expected.</summary>
    public void PlanCheckIn(DateTime? plannedAt, Receptionist by, DateTime now)
    {
        if (plannedAt == PlannedCheckInAt)
        {
            throw new BusinessRuleException($"Room {Number} already has this planned check-in.");
        }

        PlannedCheckInAt = plannedAt;

        string details = plannedAt == null
            ? "Planned check-in cleared."
            : $"Planned check-in set to {plannedAt:dd.MM HH:mm}.";
        Record(by, OperationType.CheckInPlanned, details, now);
    }

    /// <summary>The front desk needs the room sooner: the cleaning becomes urgent with a new deadline.</summary>
    public void RequestUrgentPreparation(DateTime neededBy, string reason, Receptionist by, DateTime now)
    {
        CleaningTask task = RequireOpenTask("request urgent preparation of");

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new BusinessRuleException("Give the reason for the urgent request.");
        }

        if (neededBy <= now)
        {
            throw new BusinessRuleException("The time the room is needed by must be in the future.");
        }

        PlannedCheckInAt = neededBy;
        task.SetPriority(TaskPriority.Urgent);
        Record(by, OperationType.UrgentPreparationRequested,
            $"Urgent, needed by {neededBy:dd.MM HH:mm}: {reason.Trim()}", now);
    }

    // ----- Manager -----

    /// <summary>Gives the waiting cleaning to a housekeeper, replacing whoever had it.</summary>
    public void AssignCleaning(Housekeeper housekeeper, Manager by, DateTime now)
    {
        RequireStatus("assign", RoomStatus.Dirty, RoomStatus.NeedsRecleaning);
        CleaningTask task = RequireOpenTask("assign");

        if (task.Housekeeper == housekeeper)
        {
            throw new BusinessRuleException($"Room {Number} is already assigned to {housekeeper.FullName}.");
        }

        string details = task.Housekeeper == null
            ? $"Assigned to {housekeeper.FullName}."
            : $"Reassigned from {task.Housekeeper.FullName} to {housekeeper.FullName}.";

        task.AssignTo(housekeeper);
        Record(by, OperationType.TaskAssigned, details, now);
    }

    public void UnassignCleaning(Manager by, DateTime now)
    {
        RequireStatus("unassign", RoomStatus.Dirty, RoomStatus.NeedsRecleaning);
        CleaningTask task = RequireOpenTask("unassign");

        if (task.Housekeeper == null)
        {
            throw new BusinessRuleException($"Room {Number} is not assigned to anyone.");
        }

        string details = $"Unassigned from {task.Housekeeper.FullName}.";
        task.AssignTo(null);
        Record(by, OperationType.TaskUnassigned, details, now);
    }

    public void ChangePriority(TaskPriority priority, Manager by, DateTime now)
    {
        CleaningTask task = RequireOpenTask("change the priority of");

        if (task.Priority == priority)
        {
            throw new BusinessRuleException(
                $"The priority of room {Number} is already {EnumLabels.Get(priority)}.");
        }

        string details =
            $"Priority changed from {EnumLabels.Get(task.Priority)} to {EnumLabels.Get(priority)}.";
        task.SetPriority(priority);
        Record(by, OperationType.PriorityChanged, details, now);
    }

    // ----- Housekeeper -----

    public void StartCleaning(Housekeeper by, DateTime now)
    {
        RequireStatus("start cleaning", RoomStatus.Dirty, RoomStatus.NeedsRecleaning);
        CleaningTask task = RequireOwnTask(by);

        task.MarkStarted(now);
        Status = RoomStatus.Cleaning;
        Record(by, OperationType.CleaningStarted, task.IsRework ? "Re-cleaning started." : "Cleaning started.", now);
    }

    /// <summary>Marks the cleaning as done, which hands the room over to quality control in the same step.</summary>
    public void FinishCleaning(Housekeeper by, DateTime now)
    {
        RequireStatus("finish cleaning", RoomStatus.Cleaning);
        CleaningTask task = RequireOwnTask(by);

        task.MarkFinished(now);
        Status = RoomStatus.AwaitingInspection;
        Record(by, OperationType.CleaningFinished, "Cleaning finished; handed over to quality control.", now);
    }

    // ----- Inspector -----

    /// <summary>Records a passed inspection; the room becomes ready for check-in.</summary>
    public void Approve(Inspector by, List<ChecklistItem> checklist, string? notes, DateTime now)
    {
        RequireStatus("inspect", RoomStatus.AwaitingInspection);
        CleaningTask task = RequireOpenTask("inspect");

        Inspection inspection = new Inspection(by, checklist, true, null, notes, now);
        task.Close(inspection, now);
        Status = RoomStatus.Ready;
        Record(by, OperationType.InspectionApproved, WithNotes("Approved; ready for check-in.", inspection.Notes), now);
    }

    /// <summary>
    /// Records a failed inspection and sends the room back to the housekeeper who cleaned it.
    /// Returns the new re-cleaning task that replaces the rejected one.
    /// </summary>
    public CleaningTask Reject(Inspector by, List<ChecklistItem> checklist, string justification, string? notes, DateTime now)
    {
        RequireStatus("inspect", RoomStatus.AwaitingInspection);
        CleaningTask task = RequireOpenTask("inspect");

        Inspection inspection = new Inspection(by, checklist, false, justification, notes, now);
        string failed = string.Join(", ", inspection.GetFailedCriteria().Select(criterion => EnumLabels.Get(criterion)));
        string reason = WithNotes($"{inspection.Justification} (failed: {failed})", inspection.Notes);

        task.Close(inspection, now);
        CleaningTask rework = new CleaningTask(task, reason, now);
        tasks.Add(rework);
        Status = RoomStatus.NeedsRecleaning;
        Record(by, OperationType.InspectionRejected, $"Sent back for re-cleaning: {reason}", now);
        return rework;
    }

    // ----- Helpers -----

    private static string WithNotes(string text, string? notes)
    {
        return notes == null ? text : $"{text} Notes: {notes}";
    }

    private void RequireStatus(string operation, params RoomStatus[] allowed)
    {
        if (!allowed.Contains(Status))
        {
            throw new InvalidRoomStateException(this, operation);
        }
    }

    private CleaningTask RequireOpenTask(string operation)
    {
        CleaningTask? task = OpenTask;
        if (task == null)
        {
            throw new InvalidRoomStateException(this, operation);
        }

        return task;
    }

    /// <summary>The open task, but only when it belongs to the given housekeeper.</summary>
    private CleaningTask RequireOwnTask(Housekeeper by)
    {
        CleaningTask task = RequireOpenTask("clean");

        if (task.Housekeeper == null)
        {
            throw new AccessDeniedException($"Room {Number} has not been assigned to a housekeeper yet.");
        }

        if (task.Housekeeper != by)
        {
            throw new AccessDeniedException($"Room {Number} is assigned to {task.Housekeeper.FullName}.");
        }

        return task;
    }

    private void Record(Employee by, OperationType operation, string details, DateTime now)
    {
        history.Add(new HistoryEntry(this, by, operation, details, now));
    }
}
