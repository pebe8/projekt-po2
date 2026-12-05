using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using HotelRoomManager.Services;
using HotelRoomManager.UI;

namespace HotelRoomManager;

public partial class App : Application
{
    private HotelService? service;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnUnhandledException;

        // The interface is in English, so dates and calendars should be too (day first, 24-hour clock).
        CultureInfo.CurrentCulture = new CultureInfo("en-GB");
        CultureInfo.CurrentUICulture = new CultureInfo("en-GB");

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

    /// <summary>
    /// The last line of defence for programming errors. Broken hotel rules never get here
    /// (the main window shows them in a red bar); anything else is reported and the program keeps running.
    /// </summary>
    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(
            "Something went wrong and the last action may not have been saved.\n\n" + e.Exception.Message,
            "HotelRoom Manager", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
