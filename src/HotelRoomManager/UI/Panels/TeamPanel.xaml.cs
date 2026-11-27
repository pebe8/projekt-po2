using System.Windows;
using System.Windows.Controls;
using HotelRoomManager.Model;
using HotelRoomManager.Services;

namespace HotelRoomManager.UI;

/// <summary>The manager's view of the team: how loaded each housekeeper is and in which order they work.</summary>
public partial class TeamPanel : UserControl, IPanel
{
    private readonly HotelService service;
    private readonly Manager manager;
    private readonly MainWindow window;

    public string Title => "Team and work order";

    public TeamPanel(HotelService service, Manager manager, MainWindow window)
    {
        this.service = service;
        this.manager = manager;
        this.window = window;
        InitializeComponent();
    }

    public void Refresh()
    {
        Housekeeper? selected = GetSelectedHousekeeper();
        Room? selectedRoom = GetSelectedRoom();

        List<HousekeeperRow> rows = service.GetEmployees<Housekeeper>()
            .Select(housekeeper => new HousekeeperRow(housekeeper, service))
            .ToList();

        TeamGrid.ItemsSource = rows;
        // Keep the same housekeeper selected; the first one when nobody was selected yet.
        TeamGrid.SelectedItem = rows.FirstOrDefault(row => row.Housekeeper == selected) ?? rows.FirstOrDefault();
        ShowQueue(selectedRoom);
    }

    private Housekeeper? GetSelectedHousekeeper()
    {
        HousekeeperRow? row = TeamGrid.SelectedItem as HousekeeperRow;
        return row?.Housekeeper;
    }

    private Room? GetSelectedRoom()
    {
        RoomRow? row = QueueGrid.SelectedItem as RoomRow;
        return row?.Room;
    }

    /// <summary>
    /// Shows the selected housekeeper's rooms in working order (the room in progress first)
    /// and selects the given room again, if it is still there.
    /// </summary>
    private void ShowQueue(Room? roomToSelect)
    {
        Housekeeper? housekeeper = GetSelectedHousekeeper();
        List<RoomRow> rows = new List<RoomRow>();

        if (housekeeper != null)
        {
            rows = service.GetQueue(housekeeper)
                .Forecast(DateTime.Now)
                .Select(forecast => new RoomRow(forecast.Task.Room, service))
                .ToList();
        }

        QueueTitle.Text = "Work order of " + (housekeeper == null ? "—" : housekeeper.FullName);
        QueueGrid.ItemsSource = rows;
        QueueGrid.SelectedItem = rows.FirstOrDefault(row => row.Room == roomToSelect);
        SortButton.IsEnabled = rows.Count > 1;
        UpdateMoveButtons();
    }

    /// <summary>Only rooms that are still waiting can change places; the one being cleaned stays first.</summary>
    private void UpdateMoveButtons()
    {
        Room? room = GetSelectedRoom();
        bool waiting = room != null && room.Status != RoomStatus.Cleaning;

        EarlierButton.IsEnabled = waiting;
        LaterButton.IsEnabled = waiting;
    }

    private void TeamGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ShowQueue(null);
    }

    private void QueueGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateMoveButtons();
    }

    private void MoveEarlier_Click(object sender, RoutedEventArgs e)
    {
        Room? room = GetSelectedRoom();
        if (room == null)
        {
            return;
        }

        window.Run(() => service.MoveEarlier(room, manager), $"Room {room.Number} moved earlier.");
    }

    private void MoveLater_Click(object sender, RoutedEventArgs e)
    {
        Room? room = GetSelectedRoom();
        if (room == null)
        {
            return;
        }

        window.Run(() => service.MoveLater(room, manager), $"Room {room.Number} moved later.");
    }

    private void Sort_Click(object sender, RoutedEventArgs e)
    {
        Housekeeper? housekeeper = GetSelectedHousekeeper();
        if (housekeeper == null)
        {
            return;
        }

        window.Run(
            () => service.SortQueue(housekeeper, manager),
            $"{housekeeper.FullName}'s rooms are ordered by re-cleaning, priority and planned check-in.");
    }
}
