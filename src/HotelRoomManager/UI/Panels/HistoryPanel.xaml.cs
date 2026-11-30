using System.Windows;
using System.Windows.Controls;
using HotelRoomManager.Model;
using HotelRoomManager.Services;

namespace HotelRoomManager.UI;

/// <summary>The operation log: who did what to which room, newest first.</summary>
public partial class HistoryPanel : UserControl, IPanel
{
    private readonly HotelService service;
    private readonly MainWindow window;

    public string Title => "History";

    public HistoryPanel(HotelService service, MainWindow window)
    {
        this.service = service;
        this.window = window;
        InitializeComponent();
    }

    public void Refresh()
    {
        // An empty box shows all rooms; otherwise the text must be a room number.
        int? roomNumber = null;
        string text = RoomFilter.Text.Trim();

        if (text != "")
        {
            if (!int.TryParse(text, out int number))
            {
                HistoryGrid.ItemsSource = null;
                window.ShowError("Check the form", $"\"{text}\" is not a room number.");
                return;
            }

            roomNumber = number;
        }

        HistoryGrid.ItemsSource = service.GetHistory(roomNumber)
            .Select(entry => new
            {
                Time = entry.Time,
                Room = entry.Room.Number,
                Operation = EnumLabels.Get(entry.Operation),
                By = entry.Employee.FullName,
                Details = entry.Details,
            })
            .ToList();
    }

    private void Show_Click(object sender, RoutedEventArgs e)
    {
        window.HideMessages();
        Refresh();
    }
}
