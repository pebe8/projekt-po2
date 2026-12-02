using HotelRoomManager.Model;
using HotelRoomManager.Services;
using Microsoft.Data.Sqlite;
using Xunit;

namespace HotelRoomManager.Tests;

/// <summary>Tests of the whole application below the windows, on a real SQLite file with the demo data.</summary>
public class HotelServiceTests : IDisposable
{
    private readonly string databasePath = Path.Combine(Path.GetTempPath(), $"hotel-test-{Guid.NewGuid()}.db");
    private HotelService service;

    private Manager Marta => service.GetEmployees<Manager>().Single();
    private Receptionist Robert => service.GetEmployees<Receptionist>().Single();
    private Inspector Irena => service.GetEmployees<Inspector>().Single();
    private Housekeeper Anna => FindHousekeeper("anna");

    public HotelServiceTests()
    {
        service = new HotelService(databasePath);
    }

    public void Dispose()
    {
        service.Dispose();
        SqliteConnection.ClearAllPools();
        File.Delete(databasePath);
    }

    private Housekeeper FindHousekeeper(string login)
    {
        return service.GetEmployees<Housekeeper>().Single(housekeeper => housekeeper.Login == login);
    }

    private Room FindRoom(int number)
    {
        return service.Rooms.Single(room => room.Number == number);
    }

    /// <summary>Closes the database and opens it again, like restarting the program.</summary>
    private void Restart()
    {
        service.Dispose();
        service = new HotelService(databasePath);
    }

    private static List<int> RoomNumbers(WorkQueue queue)
    {
        return queue.Waiting.Select(task => task.Room.Number).ToList();
    }

    [Fact]
    public void A_new_database_is_filled_with_the_demo_hotel()
    {
        Assert.Equal(24, service.Rooms.Count);
        Assert.Equal(7, service.Employees.Count);
        Assert.Equal(4, service.GetEmployees<Housekeeper>().Count);

        foreach (RoomStatus status in Enum.GetValues<RoomStatus>())
        {
            Assert.Contains(service.Rooms, room => room.Status == status);
        }

        Assert.Contains(service.Rooms, room => service.IsAtRisk(room));
        Assert.NotEmpty(service.GetHistory(null));
    }

    [Fact]
    public void Signing_in_needs_the_right_password()
    {
        Assert.IsType<Manager>(service.SignIn("marta", "hotel123"));
        Assert.IsType<Housekeeper>(service.SignIn(" ANNA ", "hotel123"));
        Assert.Null(service.SignIn("marta", "wrong"));
        Assert.Null(service.SignIn("nobody", "hotel123"));
        Assert.Null(service.SignIn("", ""));
    }

    [Fact]
    public void Everything_is_still_there_after_a_restart()
    {
        service.CheckOutGuest(FindRoom(102), Robert);
        service.Assign(FindRoom(102), Anna, Marta);
        service.ChangePriority(FindRoom(102), TaskPriority.Elevated, Marta);
        service.PlanCheckIn(FindRoom(102), DateTime.Today.AddDays(1).AddHours(14), Robert);

        Restart();

        Room room = FindRoom(102);
        Assert.Equal(RoomStatus.Dirty, room.Status);
        Assert.Equal(DateTime.Today.AddDays(1).AddHours(14), room.PlannedCheckInAt);
        Assert.Equal(TaskPriority.Elevated, room.OpenTask!.Priority);
        Assert.Same(Anna, room.OpenTask.Housekeeper);
        Assert.Equal(4, service.GetHistory(102).Count);
        Assert.Equal("Marta Nowak", service.GetHistory(102).First(entry => entry.Operation == OperationType.TaskAssigned).Employee.FullName);
    }

    [Fact]
    public void A_whole_cycle_with_a_rejection_works_and_is_saved()
    {
        Room room = FindRoom(104);                                      // assigned to Anna, waiting
        service.FinishCleaning(FindRoom(105), Anna);                    // Anna was cleaning 105

        service.StartCleaning(room, Anna);
        service.FinishCleaning(room, Anna);
        Assert.Contains(room, service.GetRoomsAwaitingInspection());

        service.Reject(room, TestData.Checklist(InspectionCriterion.Bedding), "Bed not made", "Check the pillows", Irena);
        Assert.Equal(RoomStatus.NeedsRecleaning, room.Status);
        Assert.Equal(104, RoomNumbers(service.GetQueue(Anna)).First());   // rework goes first

        service.StartCleaning(room, Anna);
        service.FinishCleaning(room, Anna);
        service.Approve(room, TestData.Checklist(), null, Irena);
        service.CheckInGuest(room, Robert);

        Restart();

        room = FindRoom(104);
        Assert.Equal(RoomStatus.Occupied, room.Status);
        Assert.Equal(2, room.Tasks.Count);
        Assert.Equal(2, room.Tasks.Count(task => task.Inspection != null));
        Inspection rejection = room.Tasks.Select(task => task.Inspection!).Single(inspection => !inspection.Approved);
        Assert.Equal(5, rejection.Items.Count);
        Assert.Equal(new List<InspectionCriterion> { InspectionCriterion.Bedding }, rejection.GetFailedCriteria());
        Assert.Equal("Irena Lewandowska", rejection.Inspector.FullName);
        Assert.Equal(3, service.GetFinishedToday(Anna).Count);        // 105 once, 104 twice
    }

    [Fact]
    public void A_housekeeper_cleans_one_room_at_a_time()
    {
        // In the demo data Anna is cleaning room 105 and room 104 waits.
        BusinessRuleException exception = Assert.Throws<BusinessRuleException>(
            () => service.StartCleaning(FindRoom(104), Anna));

        Assert.Contains("105", exception.Message);
        Assert.Equal(RoomStatus.Dirty, FindRoom(104).Status);
    }

    [Fact]
    public void A_new_assignment_and_a_priority_change_follow_the_order_of_work()
    {
        Housekeeper beata = FindHousekeeper("beata");                    // waiting: 205 (elevated), 206
        Assert.Equal(new List<int> { 205, 206 }, RoomNumbers(service.GetQueue(beata)));

        service.Assign(FindRoom(305), beata, Marta);                // standard, but waiting longer than 206
        Assert.Equal(new List<int> { 205, 305, 206 }, RoomNumbers(service.GetQueue(beata)));

        service.ChangePriority(FindRoom(305), TaskPriority.Urgent, Marta);
        Assert.Equal(new List<int> { 305, 205, 206 }, RoomNumbers(service.GetQueue(beata)));

        service.RequestUrgentPreparation(FindRoom(206), DateTime.Now.AddMinutes(30), "Early arrival", Robert);
        Assert.Equal(new List<int> { 206, 305, 205 }, RoomNumbers(service.GetQueue(beata)));
    }

    [Fact]
    public void The_manager_can_reorder_a_queue_and_sort_it_back()
    {
        Housekeeper beata = FindHousekeeper("beata");

        service.MoveLater(FindRoom(205), Marta);
        Restart();
        beata = FindHousekeeper("beata");
        Assert.Equal(new List<int> { 206, 205 }, RoomNumbers(service.GetQueue(beata)));

        service.SortQueue(beata, Marta);
        Assert.Equal(new List<int> { 205, 206 }, RoomNumbers(service.GetQueue(beata)));

        Assert.Throws<BusinessRuleException>(() => service.MoveEarlier(FindRoom(205), Marta));
        Assert.Throws<BusinessRuleException>(() => service.MoveEarlier(FindRoom(101), Marta));   // not in any queue
    }

    [Fact]
    public void The_forecast_and_the_risk_flag_follow_the_queue()
    {
        // Room 204 is urgent, needed in 25 minutes, and nobody is assigned: a double room takes 35.
        Assert.True(service.IsAtRisk(FindRoom(204)));
        Assert.Null(service.GetForecast(FindRoom(204)));

        // Room 105 is being cleaned by Anna, so it has a forecast.
        TaskForecast? forecast = service.GetForecast(FindRoom(105));
        Assert.NotNull(forecast);
        Assert.True(forecast.End > DateTime.Now);

        // A ready room is never at risk.
        Assert.False(service.IsAtRisk(FindRoom(201)));
    }

    [Fact]
    public void The_history_can_be_narrowed_to_one_room()
    {
        List<HistoryEntry> all = service.GetHistory(null);
        List<HistoryEntry> one = service.GetHistory(108);

        Assert.True(all.Count > one.Count);
        Assert.All(one, entry => Assert.Equal(108, entry.Room.Number));
        Assert.Equal(OperationType.InspectionRejected, one.First().Operation);   // newest first
        Assert.Empty(service.GetHistory(999));
    }

    [Fact]
    public void Resetting_brings_the_demo_data_back()
    {
        service.CheckOutGuest(FindRoom(102), Robert);
        Assert.Equal(RoomStatus.Dirty, FindRoom(102).Status);

        service.ResetDemoData();

        Assert.Equal(24, service.Rooms.Count);
        Assert.Equal(RoomStatus.Occupied, FindRoom(102).Status);
        Assert.NotNull(service.SignIn("marta", "hotel123"));
    }
}
