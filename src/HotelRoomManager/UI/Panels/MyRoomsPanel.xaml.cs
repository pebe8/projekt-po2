using System.Windows;
using System.Windows.Controls;
using HotelRoomManager.Model;
using HotelRoomManager.Services;

namespace HotelRoomManager.UI;

/// <summary>The housekeeper's panel: today's rooms in working order, and starting and finishing each one.</summary>
public partial class MyRoomsPanel : UserControl, IPanel
{
    private readonly HotelService service;
    private readonly Housekeeper housekeeper;
    private readonly MainWindow window;

    public string Title => "My rooms";

    public MyRoomsPanel(HotelService service, Housekeeper housekeeper, MainWindow window)
    {
        this.service = service;
        this.housekeeper = housekeeper;
        this.window = window;
        InitializeComponent();
    }

    public void Refresh()
    {
        Room? selected = GetSelectedRoom();

        // Rooms to clean, in the order planned by the manager; the room in progress is first.
        List<RoomRow> rows = service.GetQueue(housekeeper)
            .Forecast(DateTime.Now)
            .Select(forecast => new RoomRow(forecast.Task.Room, service))
            .ToList();

        QueueGrid.ItemsSource = rows;
        QueueGrid.SelectedItem = rows.FirstOrDefault(row => row.Room == selected);
        ShowSelectedRoom();

        // Rooms finished today and what became of them.
        FinishedGrid.ItemsSource = service.GetFinishedToday(housekeeper)
            .Select(task => new
            {
                Number = task.Room.Number,
                Type = EnumLabels.Get(task.Room.Type),
                FinishedAt = task.FinishedAt,
                Status = Badge.For(task.Room.Status),
            })
            .ToList();
    }

    private Room? GetSelectedRoom()
    {
        RoomRow? row = QueueGrid.SelectedItem as RoomRow;
        return row?.Room;
    }

    private void ShowSelectedRoom()
    {
        Room? room = GetSelectedRoom();

        // Selecting a room never starts it; cleaning begins only with the Start button.
        StartButton.IsEnabled = room != null && room.Status != RoomStatus.Cleaning;
        FinishButton.IsEnabled = room != null && room.Status == RoomStatus.Cleaning;

        string? reworkReason = room?.OpenTask?.ReworkReason;
        ReworkText.Text = reworkReason;
        ReworkBar.Visibility = reworkReason == null ? Visibility.Collapsed : Visibility.Visible;
    }

    private void QueueGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ShowSelectedRoom();
    }

    private void Start_Click(object sender, RoutedEventArgs e)
    {
        Room? room = GetSelectedRoom();
        if (room == null)
        {
            return;
        }

        window.Run(
            () => service.StartCleaning(room, housekeeper),
            $"Cleaning of room {room.Number} started.");
    }

    private void Finish_Click(object sender, RoutedEventArgs e)
    {
        Room? room = GetSelectedRoom();
        if (room == null)
        {
            return;
        }

        window.Run(
            () => service.FinishCleaning(room, housekeeper),
            $"Room {room.Number} is cleaned and has been handed over to quality control.");
    }
}
