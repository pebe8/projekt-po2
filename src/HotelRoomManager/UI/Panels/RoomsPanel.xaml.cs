using System.Windows;
using System.Windows.Controls;
using HotelRoomManager.Model;
using HotelRoomManager.Services;

namespace HotelRoomManager.UI;

/// <summary>The manager's main panel: every room and its status, who cleans it, and how urgent it is.</summary>
public partial class RoomsPanel : UserControl, IPanel
{
    private readonly HotelService service;
    private readonly Manager manager;
    private readonly MainWindow window;

    public string Title => "Rooms";

    public RoomsPanel(HotelService service, Manager manager, MainWindow window)
    {
        this.service = service;
        this.manager = manager;
        this.window = window;
        InitializeComponent();

        PriorityBox.ItemsSource = Enum.GetValues<TaskPriority>()
            .Select(priority => new Option<TaskPriority>(priority, EnumLabels.Get(priority)))
            .ToList();

        // The status filter: "All statuses" (no value) followed by every status.
        List<Option<RoomStatus?>> statuses = new List<Option<RoomStatus?>>();
        statuses.Add(new Option<RoomStatus?>(null, "All statuses"));
        foreach (RoomStatus status in Enum.GetValues<RoomStatus>())
        {
            statuses.Add(new Option<RoomStatus?>(status, EnumLabels.Get(status)));
        }

        StatusFilter.ItemsSource = statuses;
        StatusFilter.SelectedIndex = 0;
    }

    public void Refresh()
    {
        Room? selected = GetSelectedRoom();

        // The housekeepers with their current load, least loaded first.
        DateTime now = DateTime.Now;
        HousekeeperBox.ItemsSource = service.GetEmployees<Housekeeper>()
            .Select(housekeeper => service.GetQueue(housekeeper))
            .OrderBy(queue => queue.Remaining(now))
            .ThenBy(queue => queue.Housekeeper.FullName)
            .Select(queue => new Option<Housekeeper>(queue.Housekeeper,
                $"{queue.Housekeeper.FullName} — {queue.Count} queued, {queue.Remaining(now) / queue.Housekeeper.DailyCapacity:P0}"))
            .ToList();

        List<RoomRow> allRows = service.Rooms.Select(room => new RoomRow(room, service)).ToList();

        SummaryText.Text =
            $"{allRows.Count} rooms · " +
            $"{allRows.Count(row => row.Room.Status == RoomStatus.Ready)} ready · " +
            $"{allRows.Count(row => IsUnassigned(row.Room))} unassigned · " +
            $"{allRows.Count(row => row.Risk != "")} at risk";

        // Apply the filters above the table.
        Option<RoomStatus?>? filter = StatusFilter.SelectedItem as Option<RoomStatus?>;
        RoomStatus? wantedStatus = filter?.Value;
        bool unassignedOnly = UnassignedOnly.IsChecked == true;

        List<RoomRow> rows = allRows
            .Where(row => wantedStatus == null || row.Room.Status == wantedStatus)
            .Where(row => !unassignedOnly || IsUnassigned(row.Room))
            .ToList();

        RoomsGrid.ItemsSource = rows;
        RoomsGrid.SelectedItem = rows.FirstOrDefault(row => row.Room == selected);
        ShowSelectedRoom();
    }

    /// <summary>A room that needs cleaning and has nobody assigned.</summary>
    private static bool IsUnassigned(Room room)
    {
        return CanBeAssigned(room) && room.OpenTask!.Housekeeper == null;
    }

    /// <summary>A housekeeper can be assigned or changed only while the room waits to be cleaned.</summary>
    private static bool CanBeAssigned(Room room)
    {
        return room.Status == RoomStatus.Dirty || room.Status == RoomStatus.NeedsRecleaning;
    }

    private Room? GetSelectedRoom()
    {
        RoomRow? row = RoomsGrid.SelectedItem as RoomRow;
        return row?.Room;
    }

    /// <summary>Starts the form on the right from the selected room's current values.</summary>
    private void ShowSelectedRoom()
    {
        Room? room = GetSelectedRoom();
        CleaningTask? task = room?.OpenTask;

        RoomTitle.Text = room == null ? "Room — select a room" : "Room " + room.Number;
        StatusBadge.Content = room == null ? null : Badge.For(room.Status);

        HousekeeperBox.SelectedItem = HousekeeperBox.Items
            .OfType<Option<Housekeeper>>()
            .FirstOrDefault(option => task != null && option.Value == task.Housekeeper);

        TaskPriority priority = task == null ? TaskPriority.Standard : task.Priority;
        PriorityBox.SelectedItem = PriorityBox.Items
            .OfType<Option<TaskPriority>>()
            .First(option => option.Value == priority);

        UpdateButtons();
    }

    /// <summary>Enables only the buttons that would change something for the selected room.</summary>
    private void UpdateButtons()
    {
        Room? room = GetSelectedRoom();
        CleaningTask? task = room?.OpenTask;
        Option<Housekeeper>? housekeeper = HousekeeperBox.SelectedItem as Option<Housekeeper>;
        Option<TaskPriority>? priority = PriorityBox.SelectedItem as Option<TaskPriority>;

        AssignButton.IsEnabled = room != null && CanBeAssigned(room)
            && housekeeper != null && housekeeper.Value != task!.Housekeeper;
        UnassignButton.IsEnabled = room != null && CanBeAssigned(room) && task!.Housekeeper != null;
        PriorityButton.IsEnabled = task != null && priority != null && priority.Value != task.Priority;
    }

    private void Filter_Changed(object sender, RoutedEventArgs e)
    {
        Refresh();
    }

    private void RoomsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ShowSelectedRoom();
    }

    private void Form_Changed(object sender, SelectionChangedEventArgs e)
    {
        UpdateButtons();
    }

    private void Assign_Click(object sender, RoutedEventArgs e)
    {
        Room? room = GetSelectedRoom();
        Option<Housekeeper>? housekeeper = HousekeeperBox.SelectedItem as Option<Housekeeper>;
        if (room == null || housekeeper == null)
        {
            return;
        }

        window.Run(
            () => service.Assign(room, housekeeper.Value, manager),
            $"Room {room.Number} assigned to {housekeeper.Value.FullName}.");
    }

    private void Unassign_Click(object sender, RoutedEventArgs e)
    {
        Room? room = GetSelectedRoom();
        if (room == null)
        {
            return;
        }

        window.Run(
            () => service.Unassign(room, manager),
            $"Room {room.Number} is unassigned again.");
    }

    private void SetPriority_Click(object sender, RoutedEventArgs e)
    {
        Room? room = GetSelectedRoom();
        Option<TaskPriority>? priority = PriorityBox.SelectedItem as Option<TaskPriority>;
        if (room == null || priority == null)
        {
            return;
        }

        window.Run(
            () => service.ChangePriority(room, priority.Value, manager),
            $"Priority of room {room.Number} set to {priority.Label}.");
    }
}
