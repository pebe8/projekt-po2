using System.Windows;
using System.Windows.Controls;
using HotelRoomManager.Model;
using HotelRoomManager.Services;

namespace HotelRoomManager.UI;

/// <summary>The inspector's panel: rooms waiting for a check, the checklist, and the verdict.</summary>
public partial class QualityControlPanel : UserControl, IPanel
{
    private readonly HotelService service;
    private readonly Inspector inspector;
    private readonly MainWindow window;

    public string Title => "Quality control";

    public QualityControlPanel(HotelService service, Inspector inspector, MainWindow window)
    {
        this.service = service;
        this.inspector = inspector;
        this.window = window;
        InitializeComponent();

        // One check box for every inspection point; the point itself is remembered in Tag.
        foreach (InspectionCriterion criterion in Enum.GetValues<InspectionCriterion>())
        {
            CheckBox box = new CheckBox();
            box.Content = EnumLabels.Get(criterion);
            box.Tag = criterion;
            box.Margin = new Thickness(0, 4, 0, 4);
            ChecklistPanel.Children.Add(box);
        }
    }

    public void Refresh()
    {
        Room? selected = GetSelectedRoom();

        List<RoomRow> rows = service.GetRoomsAwaitingInspection()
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

    /// <summary>A newly selected room gets an empty form: unticked means "not passed".</summary>
    private void ShowSelectedRoom()
    {
        Room? room = GetSelectedRoom();

        RoomTitle.Text = "Inspection of room " + (room == null ? "— select a room" : room.Number.ToString());
        ApproveButton.IsEnabled = room != null;
        RejectButton.IsEnabled = room != null;

        string? reworkReason = room?.OpenTask?.ReworkReason;
        ReworkText.Text = reworkReason;
        ReworkBar.Visibility = reworkReason == null ? Visibility.Collapsed : Visibility.Visible;

        foreach (CheckBox box in ChecklistPanel.Children.OfType<CheckBox>())
        {
            box.IsChecked = false;
        }

        NotesBox.Text = "";
        JustificationBox.Text = "";
    }

    /// <summary>Reads the check boxes into the list of results the inspection needs.</summary>
    private List<ChecklistItem> ReadChecklist()
    {
        return ChecklistPanel.Children
            .OfType<CheckBox>()
            .Select(box => new ChecklistItem((InspectionCriterion)box.Tag, box.IsChecked == true))
            .ToList();
    }

    private void RoomsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ShowSelectedRoom();
    }

    private void Approve_Click(object sender, RoutedEventArgs e)
    {
        Room? room = GetSelectedRoom();
        if (room == null)
        {
            return;
        }

        List<ChecklistItem> checklist = ReadChecklist();
        string notes = NotesBox.Text;

        window.Run(
            () => service.Approve(room, checklist, notes, inspector),
            $"Room {room.Number} approved: ready for check-in.");
    }

    private void Reject_Click(object sender, RoutedEventArgs e)
    {
        Room? room = GetSelectedRoom();
        if (room == null)
        {
            return;
        }

        List<ChecklistItem> checklist = ReadChecklist();
        string justification = JustificationBox.Text;
        string notes = NotesBox.Text;

        window.Run(
            () => service.Reject(room, checklist, justification, notes, inspector),
            $"Room {room.Number} sent back for re-cleaning.");
    }
}
