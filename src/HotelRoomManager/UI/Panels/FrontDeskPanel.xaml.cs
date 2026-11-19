using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using HotelRoomManager.Model;
using HotelRoomManager.Services;

namespace HotelRoomManager.UI;

/// <summary>The receptionist's panel: room status at a glance, guests in and out, and when a room is needed.</summary>
public partial class FrontDeskPanel : UserControl, IPanel
{
    private readonly HotelService service;
    private readonly Receptionist receptionist;
    private readonly MainWindow window;

    public string Title => "Front desk";

    public FrontDeskPanel(HotelService service, Receptionist receptionist, MainWindow window)
    {
        this.service = service;
        this.receptionist = receptionist;
        this.window = window;
        InitializeComponent();
    }

    public void Refresh()
    {
        Room? selected = GetSelectedRoom();
        string search = SearchBox.Text.Trim();

        // Rooms whose number starts with the typed text.
        List<RoomRow> rows = service.Rooms
            .Where(room => room.Number.ToString().StartsWith(search))
            .Select(room => new RoomRow(room, service))
            .ToList();

        RoomsGrid.ItemsSource = rows;
        RoomsGrid.SelectedItem = rows.FirstOrDefault(row => row.Room == selected);
        ShowSelectedRoom();
    }

    private Room? GetSelectedRoom()
    {
        RoomRow? row = RoomsGrid.SelectedItem as RoomRow;
        return row?.Room;
    }

    /// <summary>Fills the form on the right from the selected room and enables the buttons that make sense.</summary>
    private void ShowSelectedRoom()
    {
        Room? room = GetSelectedRoom();

        RoomTitle.Text = room == null ? "Room — select a room" : "Room " + room.Number;
        StatusBadge.Content = room == null ? null : Badge.For(room.Status);

        CheckOutButton.IsEnabled = room != null && room.Status == RoomStatus.Occupied;
        CheckInButton.IsEnabled = room != null && room.Status == RoomStatus.Ready;
        SavePlanButton.IsEnabled = room != null;
        ClearPlanButton.IsEnabled = room != null && room.PlannedCheckInAt != null;
        // Urgency is about a cleaning that is under way, so the room must have one.
        UrgentButton.IsEnabled = room != null && room.OpenTask != null;

        DateTime? planned = room?.PlannedCheckInAt;
        PlannedDate.SelectedDate = planned == null ? DateTime.Today : planned.Value.Date;
        PlannedTime.Text = planned == null ? "" : planned.Value.ToString("HH:mm");
        NeededDate.SelectedDate = DateTime.Today;
        NeededTime.Text = "";
        ReasonBox.Text = "";
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        Refresh();
    }

    private void RoomsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ShowSelectedRoom();
    }

    private void CheckOut_Click(object sender, RoutedEventArgs e)
    {
        Room? room = GetSelectedRoom();
        if (room == null)
        {
            return;
        }

        window.Run(
            () => service.CheckOutGuest(room, receptionist),
            $"Guest checked out of room {room.Number}; housekeeping has been notified.");
    }

    private void CheckIn_Click(object sender, RoutedEventArgs e)
    {
        Room? room = GetSelectedRoom();
        if (room == null)
        {
            return;
        }

        window.Run(
            () => service.CheckInGuest(room, receptionist),
            $"Guest checked into room {room.Number}.");
    }

    private void SavePlan_Click(object sender, RoutedEventArgs e)
    {
        Room? room = GetSelectedRoom();
        if (room == null || !TryReadDateTime(PlannedDate, PlannedTime, out DateTime plannedAt))
        {
            return;
        }

        window.Run(
            () => service.PlanCheckIn(room, plannedAt, receptionist),
            $"Planned check-in saved for room {room.Number}.");
    }

    private void ClearPlan_Click(object sender, RoutedEventArgs e)
    {
        Room? room = GetSelectedRoom();
        if (room == null)
        {
            return;
        }

        window.Run(
            () => service.PlanCheckIn(room, null, receptionist),
            $"Planned check-in cleared for room {room.Number}.");
    }

    private void Urgent_Click(object sender, RoutedEventArgs e)
    {
        Room? room = GetSelectedRoom();
        if (room == null || !TryReadDateTime(NeededDate, NeededTime, out DateTime neededBy))
        {
            return;
        }

        string reason = ReasonBox.Text;
        window.Run(
            () => service.RequestUrgentPreparation(room, neededBy, reason, receptionist),
            $"Housekeeping now treats room {room.Number} as urgent.");
    }

    /// <summary>Joins the chosen date and the typed "HH:mm" time. Shows an error and returns false when they are not valid.</summary>
    private bool TryReadDateTime(DatePicker datePicker, TextBox timeBox, out DateTime result)
    {
        result = default;

        if (datePicker.SelectedDate == null)
        {
            window.ShowError("Check the form", "Choose a date.");
            return false;
        }

        string[] formats = { "H:mm", "HH:mm" };
        bool timeIsValid = DateTime.TryParseExact(timeBox.Text.Trim(), formats,
            CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime time);

        if (!timeIsValid)
        {
            window.ShowError("Check the form", "Enter the time as HH:mm, for example 14:30.");
            return false;
        }

        result = datePicker.SelectedDate.Value.Date + time.TimeOfDay;
        return true;
    }
}
