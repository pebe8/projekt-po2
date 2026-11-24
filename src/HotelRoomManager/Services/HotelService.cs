using HotelRoomManager.Data;
using HotelRoomManager.Model;
using Microsoft.EntityFrameworkCore;

namespace HotelRoomManager.Services;

/// <summary>
/// Everything the windows can do with the hotel. Each operation changes the rooms through the
/// methods of <see cref="Room"/> (which check the rules) and then saves the changes to the database.
/// The methods take the exact kind of employee that is allowed to perform them, so for example
/// only a <see cref="Manager"/> can be passed to <see cref="Assign"/>.
/// </summary>
public class HotelService : IDisposable
{
    private readonly HotelDbContext db;

    public List<Employee> Employees { get; private set; } = new List<Employee>();

    public List<Room> Rooms { get; private set; } = new List<Room>();

    /// <summary>Opens the database file; a new database is created and filled with demo data.</summary>
    public HotelService(string databasePath)
    {
        db = new HotelDbContext(databasePath);

        bool created = db.Database.EnsureCreated();
        if (created)
        {
            DemoData.Fill(db);
        }

        Load();
    }

    public void Dispose()
    {
        db.Dispose();
    }

    /// <summary>Throws everything away and starts again with fresh demo data.</summary>
    public void ResetDemoData()
    {
        db.ChangeTracker.Clear();
        db.Database.EnsureDeleted();
        db.Database.EnsureCreated();
        DemoData.Fill(db);
        Load();
    }

    /// <summary>Returns the employee, or null when the login or the password is wrong.</summary>
    public Employee? SignIn(string login, string password)
    {
        string wanted = login.Trim().ToLower();
        Employee? employee = Employees.FirstOrDefault(e => e.Login == wanted);

        if (employee == null || !PasswordHasher.Verify(password, employee.PasswordHash))
        {
            return null;
        }

        return employee;
    }

    /// <summary>All employees of one kind, for example GetEmployees&lt;Housekeeper&gt;().</summary>
    public List<T> GetEmployees<T>() where T : Employee
    {
        return Employees.OfType<T>().ToList();
    }

    // ----- Reception -----

    public void CheckOutGuest(Room room, Receptionist receptionist)
    {
        room.CheckOutGuest(receptionist, DateTime.Now);
        db.SaveChanges();
    }

    public void CheckInGuest(Room room, Receptionist receptionist)
    {
        room.CheckInGuest(receptionist, DateTime.Now);
        db.SaveChanges();
    }

    /// <summary>Sets or clears (null) the planned check-in time.</summary>
    public void PlanCheckIn(Room room, DateTime? plannedAt, Receptionist receptionist)
    {
        room.PlanCheckIn(plannedAt, receptionist, DateTime.Now);
        db.SaveChanges();
    }

    /// <summary>The room is needed early: the cleaning becomes urgent and moves up its queue.</summary>
    public void RequestUrgentPreparation(Room room, DateTime neededBy, string reason, Receptionist receptionist)
    {
        room.RequestUrgentPreparation(neededBy, reason, receptionist, DateTime.Now);
        PlaceInQueue(room.OpenTask!);
        db.SaveChanges();
    }

    // ----- Manager -----

    /// <summary>Assigns (or reassigns) the room and puts it into the housekeeper's queue.</summary>
    public void Assign(Room room, Housekeeper housekeeper, Manager manager)
    {
        room.AssignCleaning(housekeeper, manager, DateTime.Now);
        PlaceInQueue(room.OpenTask!);
        db.SaveChanges();
    }

    public void Unassign(Room room, Manager manager)
    {
        room.UnassignCleaning(manager, DateTime.Now);
        db.SaveChanges();
    }

    /// <summary>Changes the priority; a room waiting in a queue moves to the place its new priority gives it.</summary>
    public void ChangePriority(Room room, TaskPriority priority, Manager manager)
    {
        room.ChangePriority(priority, manager, DateTime.Now);
        PlaceInQueue(room.OpenTask!);
        db.SaveChanges();
    }

    /// <summary>Moves the room one place earlier in its housekeeper's queue.</summary>
    public void MoveEarlier(Room room, Manager manager)
    {
        CleaningTask task = GetQueuedTask(room);
        GetQueue(task.Housekeeper!).MoveEarlier(task);
        db.SaveChanges();
    }

    /// <summary>Moves the room one place later in its housekeeper's queue.</summary>
    public void MoveLater(Room room, Manager manager)
    {
        CleaningTask task = GetQueuedTask(room);
        GetQueue(task.Housekeeper!).MoveLater(task);
        db.SaveChanges();
    }

    /// <summary>Puts a housekeeper's whole queue back into the hotel's order of work.</summary>
    public void SortQueue(Housekeeper housekeeper, Manager manager)
    {
        GetQueue(housekeeper).Sort();
        db.SaveChanges();
    }

    // ----- Housekeeper -----

    /// <summary>Starts cleaning an assigned room. A housekeeper cleans one room at a time.</summary>
    public void StartCleaning(Room room, Housekeeper housekeeper)
    {
        CleaningTask? current = GetQueue(housekeeper).InProgress;
        if (current != null)
        {
            throw new BusinessRuleException($"Finish cleaning room {current.Room.Number} before starting another one.");
        }

        room.StartCleaning(housekeeper, DateTime.Now);
        db.SaveChanges();
    }

    /// <summary>Finishes the cleaning; the room goes straight to quality control.</summary>
    public void FinishCleaning(Room room, Housekeeper housekeeper)
    {
        room.FinishCleaning(housekeeper, DateTime.Now);
        db.SaveChanges();
    }

    // ----- Inspector -----

    public void Approve(Room room, List<ChecklistItem> checklist, string? notes, Inspector inspector)
    {
        room.Approve(inspector, checklist, notes, DateTime.Now);
        db.SaveChanges();
    }

    /// <summary>Sends the room back; the re-cleaning goes to the front of the same housekeeper's queue.</summary>
    public void Reject(Room room, List<ChecklistItem> checklist, string justification, string? notes, Inspector inspector)
    {
        CleaningTask rework = room.Reject(inspector, checklist, justification, notes, DateTime.Now);
        PlaceInQueue(rework);
        db.SaveChanges();
    }

    // ----- Reading -----

    /// <summary>The line-up of one housekeeper: the room in progress and the waiting rooms in order.</summary>
    public WorkQueue GetQueue(Housekeeper housekeeper)
    {
        return new WorkQueue(housekeeper, Rooms);
    }

    /// <summary>When the room's cleaning is expected to start and end; null when nobody is working on it.</summary>
    public TaskForecast? GetForecast(Room room)
    {
        CleaningTask? task = room.OpenTask;
        if (task == null || task.Housekeeper == null)
        {
            return null;
        }

        return GetQueue(task.Housekeeper).Forecast(DateTime.Now).FirstOrDefault(forecast => forecast.Task == task);
    }

    /// <summary>True when the room is unlikely to be ready by the planned check-in.</summary>
    public bool IsAtRisk(Room room)
    {
        CleaningTask? task = room.OpenTask;
        if (task == null || room.PlannedCheckInAt == null)
        {
            return false;
        }

        DateTime now = DateTime.Now;
        TaskForecast? forecast = GetForecast(room);

        if (forecast != null)
        {
            return forecast.IsAtRisk;
        }

        if (task.IsWaiting)
        {
            // Nobody is on it yet: at risk if it could not be done in time even when started now.
            return now + task.Estimate > room.PlannedCheckInAt;
        }

        // Cleaned, but not yet approved by the inspector.
        return now > room.PlannedCheckInAt;
    }

    /// <summary>The cleanings the housekeeper finished today, newest first.</summary>
    public List<CleaningTask> GetFinishedToday(Housekeeper housekeeper)
    {
        return Rooms
            .SelectMany(room => room.Tasks)
            .Where(task => task.Housekeeper == housekeeper && task.FinishedAt >= DateTime.Today)
            .OrderByDescending(task => task.FinishedAt)
            .ToList();
    }

    /// <summary>Rooms waiting for the inspector, most pressing first (the same order as in the cleaning queues).</summary>
    public List<Room> GetRoomsAwaitingInspection()
    {
        return Rooms
            .Where(room => room.Status == RoomStatus.AwaitingInspection)
            .OrderBy(room => room.OpenTask)
            .ToList();
    }

    /// <summary>The newest operations first; for one room, or for all rooms when the number is null.</summary>
    public List<HistoryEntry> GetHistory(int? roomNumber)
    {
        return Rooms
            .Where(room => roomNumber == null || room.Number == roomNumber)
            .SelectMany(room => room.History)
            .OrderByDescending(entry => entry.Time)
            .ThenByDescending(entry => entry.Id)
            .Take(200)
            .ToList();
    }

    // ----- Helpers -----

    private void Load()
    {
        Employees = db.Employees.OrderBy(employee => employee.Id).ToList();

        Rooms = db.Rooms
            .Include(room => room.Tasks).ThenInclude(task => task.Inspection).ThenInclude(inspection => inspection!.Items)
            .Include(room => room.History)
            .OrderBy(room => room.Number)
            .ToList();
    }

    /// <summary>Puts a waiting, assigned task at the right place of its housekeeper's queue.</summary>
    private void PlaceInQueue(CleaningTask task)
    {
        if (task.IsWaiting && task.Housekeeper != null)
        {
            GetQueue(task.Housekeeper).Place(task);
        }
    }

    private static CleaningTask GetQueuedTask(Room room)
    {
        CleaningTask? task = room.OpenTask;
        if (task == null || !task.IsWaiting || task.Housekeeper == null)
        {
            throw new BusinessRuleException($"Room {room.Number} is not waiting in anyone's queue.");
        }

        return task;
    }
}
