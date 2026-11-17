using System.Windows;
using HotelRoomManager.Data;
using HotelRoomManager.Model;
using HotelRoomManager.Services;

namespace HotelRoomManager.UI;

public partial class LoginWindow : Window
{
    private readonly HotelService service;

    public LoginWindow(HotelService service)
    {
        this.service = service;
        InitializeComponent();

        DemoPasswordText.Text = DemoData.Password;
        LoginBox.Focus();
    }

    private void SignIn_Click(object sender, RoutedEventArgs e)
    {
        Employee? employee = service.SignIn(LoginBox.Text, PasswordBox.Password);

        if (employee == null)
        {
            ShowMessage("The login or the password is incorrect.", "ErrorBar");
            return;
        }

        new MainWindow(service, employee).Show();
        Close();
    }

    private void ResetDemoData_Click(object sender, RoutedEventArgs e)
    {
        MessageBoxResult answer = MessageBox.Show(
            "All rooms, tasks and history will be replaced with fresh demo data for today. Continue?",
            "Reset demo data", MessageBoxButton.YesNo, MessageBoxImage.Question);

        if (answer == MessageBoxResult.Yes)
        {
            service.ResetDemoData();
            ShowMessage("The demo data has been reset.", "SuccessBar");
        }
    }

    /// <summary>Shows a message in a red ("ErrorBar") or green ("SuccessBar") bar under the button.</summary>
    private void ShowMessage(string text, string barStyle)
    {
        MessageText.Text = text;
        MessageBar.Style = (Style)FindResource(barStyle);
        MessageBar.Visibility = Visibility.Visible;
    }
}
