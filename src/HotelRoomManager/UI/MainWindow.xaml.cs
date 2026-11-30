using System.Windows;
using System.Windows.Controls;
using HotelRoomManager.Model;
using HotelRoomManager.Services;

namespace HotelRoomManager.UI;

/// <summary>
/// The window of a signed-in employee: a menu with the panels of their role on the left and
/// the chosen panel on the right. The window knows the panels only as <see cref="IPanel"/>.
/// </summary>
public partial class MainWindow : Window
{
    private readonly HotelService service;
    private readonly List<IPanel> panels = new List<IPanel>();

    public MainWindow(HotelService service, Employee employee)
    {
        this.service = service;
        InitializeComponent();

        UserName.Text = employee.FullName;
        UserRole.Text = employee.RoleName;

        // Each role gets its own panels.
        if (employee is Manager manager)
        {
            panels.Add(new RoomsPanel(service, manager, this));
            panels.Add(new TeamPanel(service, manager, this));
            panels.Add(new HistoryPanel(service, this));
        }
        else if (employee is Housekeeper housekeeper)
        {
            panels.Add(new MyRoomsPanel(service, housekeeper, this));
        }
        else if (employee is Inspector inspector)
        {
            panels.Add(new QualityControlPanel(service, inspector, this));
        }
        else if (employee is Receptionist receptionist)
        {
            panels.Add(new FrontDeskPanel(service, receptionist, this));
        }

        PanelList.ItemsSource = panels.Select(panel => panel.Title).ToList();
        PanelList.SelectedIndex = 0;
    }

    /// <summary>
    /// Runs one operation for a panel. A broken hotel rule is shown in the red bar instead of
    /// crashing the program. After a success the green bar is shown and the panel loads fresh data.
    /// </summary>
    public void Run(Action operation, string successMessage)
    {
        HideMessages();

        try
        {
            operation();
        }
        catch (HotelException exception)
        {
            // Nothing was changed, so the panel keeps what the user typed.
            ShowError(exception.Title, exception.Message);
            return;
        }

        SuccessText.Text = successMessage;
        SuccessBar.Visibility = Visibility.Visible;
        panels[PanelList.SelectedIndex].Refresh();
    }

    public void ShowError(string title, string message)
    {
        HideMessages();
        ErrorTitle.Text = title;
        ErrorText.Text = message;
        ErrorBar.Visibility = Visibility.Visible;
    }

    public void HideMessages()
    {
        ErrorBar.Visibility = Visibility.Collapsed;
        SuccessBar.Visibility = Visibility.Collapsed;
    }

    private void PanelList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        IPanel panel = panels[PanelList.SelectedIndex];

        HideMessages();
        PanelTitle.Text = panel.Title;
        PanelHost.Content = panel;
        panel.Refresh();
    }

    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        HideMessages();
        panels[PanelList.SelectedIndex].Refresh();
    }

    private void SignOut_Click(object sender, RoutedEventArgs e)
    {
        new LoginWindow(service).Show();
        Close();
    }
}
