using HotelRoomManager.Model;
using Xunit;
using static HotelRoomManager.Tests.TestData;

namespace HotelRoomManager.Tests;

public class WorkQueueTests
{
    private static List<int> RoomNumbers(WorkQueue queue)
    {
        return queue.Waiting.Select(task => task.Room.Number).ToList();
    }

    [Fact]
    public void Sorting_puts_rework_first_then_priority_then_the_earlier_check_in()
    {
        Room plain = AssignedRoom(101, Anna);
        Room laterCheckIn = AssignedRoom(102, Anna);
        laterCheckIn.PlanCheckIn(Now.AddHours(5), Robert, Now);
        Room earlierCheckIn = AssignedRoom(103, Anna);
        earlierCheckIn.PlanCheckIn(Now.AddHours(2), Robert, Now);
        Room elevated = AssignedRoom(104, Anna);
        elevated.ChangePriority(TaskPriority.Elevated, Marta, Now);
        Room rework = CleanedRoom(105, Anna);
        rework.Reject(Irena, Checklist(InspectionCriterion.Floors), "Dust", null, Now.AddMinutes(40));

        WorkQueue queue = new WorkQueue(Anna, new[] { plain, laterCheckIn, earlierCheckIn, elevated, rework });
        queue.Sort();

        Assert.Equal(new List<int> { 105, 104, 103, 102, 101 }, RoomNumbers(queue));
        Assert.Equal(1, rework.OpenTask!.QueuePosition);
        Assert.Equal(5, plain.OpenTask!.QueuePosition);
    }

    [Fact]
    public void The_queue_holds_only_the_housekeepers_own_unfinished_rooms()
    {
        Room waiting = AssignedRoom(101, Anna);
        Room inProgress = AssignedRoom(102, Anna);
        inProgress.StartCleaning(Anna, Now);
        Room finished = CleanedRoom(103, Anna);
        Room someoneElses = AssignedRoom(104, Beata);
        Room unassigned = DirtyRoom(105);

        WorkQueue queue = new WorkQueue(Anna, new[] { waiting, inProgress, finished, someoneElses, unassigned });

        Assert.Equal(new List<int> { 101 }, RoomNumbers(queue));
        Assert.Same(inProgress.OpenTask, queue.InProgress);
        Assert.Equal(2, queue.Count);
    }

    [Fact]
    public void Placing_a_task_keeps_the_managers_manual_order_of_the_others()
    {
        Room first = AssignedRoom(101, Anna);
        Room second = AssignedRoom(102, Anna);
        Room[] rooms = { first, second };

        WorkQueue queue = new WorkQueue(Anna, rooms);
        queue.Sort();
        queue.MoveEarlier(second.OpenTask!);            // manual order: 102, 101

        Room urgent = AssignedRoom(103, Anna);
        urgent.ChangePriority(TaskPriority.Urgent, Marta, Now);
        Room standard = AssignedRoom(104, Anna);
        WorkQueue reloaded = new WorkQueue(Anna, new[] { first, second, urgent, standard });
        reloaded.Place(urgent.OpenTask!);
        reloaded.Place(standard.OpenTask!);

        Assert.Equal(new List<int> { 103, 102, 101, 104 }, RoomNumbers(reloaded));
    }

    [Fact]
    public void Moving_swaps_neighbours_and_refuses_to_leave_the_queue()
    {
        Room first = AssignedRoom(101, Anna);
        Room second = AssignedRoom(102, Anna);
        Room third = AssignedRoom(103, Anna);
        WorkQueue queue = new WorkQueue(Anna, new[] { first, second, third });
        queue.Sort();

        queue.MoveLater(first.OpenTask!);
        Assert.Equal(new List<int> { 102, 101, 103 }, RoomNumbers(queue));

        queue.MoveEarlier(third.OpenTask!);
        Assert.Equal(new List<int> { 102, 103, 101 }, RoomNumbers(queue));

        Assert.Throws<BusinessRuleException>(() => queue.MoveEarlier(second.OpenTask!));
        Assert.Throws<BusinessRuleException>(() => queue.MoveLater(first.OpenTask!));
    }

    [Fact]
    public void The_forecast_plans_one_room_after_another()
    {
        Room inProgress = AssignedRoom(101, Anna);              // double room: 35 minutes
        inProgress.StartCleaning(Anna, Now.AddMinutes(-20));    // 15 minutes left
        Room next = AssignedRoom(102, Anna);
        Room last = AssignedRoom(103, Anna);
        last.PlanCheckIn(Now.AddMinutes(60), Robert, Now);

        WorkQueue queue = new WorkQueue(Anna, new[] { inProgress, next, last });
        queue.Sort();                                            // 103 has a check-in, so it goes before 102
        List<TaskForecast> forecast = queue.Forecast(Now);

        Assert.Equal(new List<int> { 101, 103, 102 }, forecast.Select(f => f.Task.Room.Number).ToList());
        Assert.Equal(Now.AddMinutes(15), forecast[0].End);
        Assert.Equal(Now.AddMinutes(15), forecast[1].Start);
        Assert.Equal(Now.AddMinutes(50), forecast[1].End);
        Assert.Equal(Now.AddMinutes(85), forecast[2].End);
        Assert.False(forecast[1].IsAtRisk);                      // ends 10 minutes before the check-in
        Assert.Equal(new Workload(85), queue.Remaining(Now));
    }

    [Fact]
    public void A_room_expected_to_end_after_the_check_in_is_at_risk()
    {
        Room first = AssignedRoom(101, Anna);
        Room second = AssignedRoom(102, Anna);
        second.PlanCheckIn(Now.AddMinutes(60), Robert, Now);

        WorkQueue queue = new WorkQueue(Anna, new[] { first, second });
        queue.Sort();
        queue.MoveLater(second.OpenTask!);                       // now it ends after 70 minutes

        TaskForecast forecast = queue.Forecast(Now).Last();

        Assert.Equal(102, forecast.Task.Room.Number);
        Assert.True(forecast.IsAtRisk);
    }
}
