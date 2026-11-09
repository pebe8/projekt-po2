namespace HotelRoomManager.Model;

/// <summary>When one task of a queue is expected to start and end.</summary>
public class TaskForecast
{
    public CleaningTask Task { get; }

    public DateTime Start { get; }

    public DateTime End { get; }

    /// <summary>True when the cleaning is expected to end after the guest's planned check-in.</summary>
    public bool IsAtRisk => Task.Room.PlannedCheckInAt != null && End > Task.Room.PlannedCheckInAt;

    public TaskForecast(CleaningTask task, DateTime start, DateTime end)
    {
        Task = task;
        Start = start;
        End = end;
    }
}

/// <summary>
/// The work lined up for one housekeeper: the room being cleaned now (if any), followed by the
/// waiting tasks in the order they should be done. The queue does not own the tasks, it only
/// arranges the ones that belong to the rooms.
/// </summary>
public class WorkQueue
{
    private readonly List<CleaningTask> waiting = new List<CleaningTask>();

    public Housekeeper Housekeeper { get; }

    /// <summary>The room being cleaned right now, if any. It is always done before the waiting tasks.</summary>
    public CleaningTask? InProgress { get; }

    /// <summary>Tasks not started yet, in working order.</summary>
    public IReadOnlyList<CleaningTask> Waiting => waiting;

    /// <summary>The number of rooms the housekeeper still has to finish.</summary>
    public int Count => waiting.Count + (InProgress == null ? 0 : 1);

    /// <summary>Picks the housekeeper's open tasks out of all rooms.</summary>
    public WorkQueue(Housekeeper housekeeper, IEnumerable<Room> rooms)
    {
        Housekeeper = housekeeper;

        foreach (Room room in rooms)
        {
            CleaningTask? task = room.OpenTask;
            if (task == null || task.Housekeeper != housekeeper)
            {
                continue;
            }

            if (task.IsInProgress)
            {
                InProgress = task;
            }
            else if (task.IsWaiting)
            {
                waiting.Add(task);
            }
        }

        // Tasks without a position (just assigned) go to the end until Place() puts them where they belong.
        waiting = waiting.OrderBy(task => task.QueuePosition ?? int.MaxValue).ToList();
    }

    /// <summary>
    /// Puts a task where the hotel's order of work wants it: before the first task it outranks.
    /// Used for a newly assigned task and after a priority change; the other tasks keep their order.
    /// </summary>
    public void Place(CleaningTask task)
    {
        waiting.Remove(task);

        int index = waiting.FindIndex(other => task.CompareTo(other) < 0);
        if (index < 0)
        {
            waiting.Add(task);
        }
        else
        {
            waiting.Insert(index, task);
        }

        Renumber();
    }

    /// <summary>Moves a waiting task one place towards the front.</summary>
    public void MoveEarlier(CleaningTask task)
    {
        int index = waiting.IndexOf(task);
        if (index <= 0)
        {
            throw new BusinessRuleException($"Room {task.Room.Number} is already first in the queue.");
        }

        waiting[index] = waiting[index - 1];
        waiting[index - 1] = task;
        Renumber();
    }

    /// <summary>Moves a waiting task one place towards the back.</summary>
    public void MoveLater(CleaningTask task)
    {
        int index = waiting.IndexOf(task);
        if (index < 0 || index == waiting.Count - 1)
        {
            throw new BusinessRuleException($"Room {task.Room.Number} is already last in the queue.");
        }

        waiting[index] = waiting[index + 1];
        waiting[index + 1] = task;
        Renumber();
    }

    /// <summary>Puts the whole queue back into the hotel's order of work (see CleaningTask.CompareTo).</summary>
    public void Sort()
    {
        waiting.Sort();
        Renumber();
    }

    /// <summary>All cleaning still ahead of the housekeeper.</summary>
    public Workload Remaining(DateTime now)
    {
        Workload total = InProgress == null ? Workload.Zero : InProgress.Remaining(now);

        foreach (CleaningTask task in waiting)
        {
            total = total + task.Estimate;
        }

        return total;
    }

    /// <summary>Plans the queue forward from now: one room at a time, in order, each taking its estimate.</summary>
    public List<TaskForecast> Forecast(DateTime now)
    {
        List<TaskForecast> forecasts = new List<TaskForecast>();
        DateTime freeAt = now;

        if (InProgress != null)
        {
            freeAt = now + InProgress.Remaining(now);
            forecasts.Add(new TaskForecast(InProgress, InProgress.StartedAt!.Value, freeAt));
        }

        foreach (CleaningTask task in waiting)
        {
            DateTime end = freeAt + task.Estimate;
            forecasts.Add(new TaskForecast(task, freeAt, end));
            freeAt = end;
        }

        return forecasts;
    }

    private void Renumber()
    {
        for (int i = 0; i < waiting.Count; i++)
        {
            waiting[i].SetQueuePosition(i + 1);
        }
    }
}
