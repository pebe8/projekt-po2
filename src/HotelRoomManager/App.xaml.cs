using System.IO;
using System.Windows;
using HotelRoomManager.Services;
using HotelRoomManager.UI;

namespace HotelRoomManager;

public partial class App : Application
{
    private HotelService? service;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // The database is a single file next to the program.
        string databasePath = Path.Combine(AppContext.BaseDirectory, "hotel.db");

        try
        {
            service = new HotelService(databasePath);
            new LoginWindow(service).Show();
        }
        catch (Exception exception)
        {
            // Without a database there is nothing to show; say why and stop.
            MessageBox.Show(
                "HotelRoom Manager could not open its database.\n\n" + exception.Message +
                "\n\nIf the file comes from an older version of the program, delete it and start again:\n" + databasePath,
                "HotelRoom Manager", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        service?.Dispose();
        base.OnExit(e);
    }
}
