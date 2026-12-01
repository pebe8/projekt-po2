using HotelRoomManager.Model;
using Xunit;
using static HotelRoomManager.Tests.TestData;

namespace HotelRoomManager.Tests;

public class RoomTests
{
    [Fact]
    public void A_room_goes_through_the_whole_cycle()
    {
        Room room = new Room(101, RoomType.Single, occupied: true);

        room.CheckOutGuest(Robert, Now);
        Assert.Equal(RoomStatus.Dirty, room.Status);
        Assert.NotNull(room.OpenTask);

        room.AssignCleaning(Anna, Marta, Now);
        Assert.Equal(Anna, room.OpenTask!.Housekeeper);

        room.StartCleaning(Anna, Now);
        Assert.Equal(RoomStatus.Cleaning, room.Status);

        room.FinishCleaning(Anna, Now.AddMinutes(25));
        Assert.Equal(RoomStatus.AwaitingInspection, room.Status);

        room.Approve(Irena, Checklist(), null, Now.AddMinutes(40));
        Assert.Equal(RoomStatus.Ready, room.Status);
        Assert.Null(room.OpenTask);

        room.CheckInGuest(Robert, Now.AddMinutes(60));
        Assert.Equal(RoomStatus.Occupied, room.Status);

        // Every step left one entry in the history.
        Assert.Equal(6, room.History.Count);
    }

    [Fact]
    public void Finishing_hands_the_room_over_to_quality_control_in_one_step()
    {
        Room room = AssignedRoom(101, Anna);
        room.StartCleaning(Anna, Now);

        room.FinishCleaning(Anna, Now.AddMinutes(30));

        Assert.Equal(RoomStatus.AwaitingInspection, room.Status);
        Assert.Equal(Now.AddMinutes(30), room.OpenTask!.FinishedAt);
    }

    [Fact]
    public void An_operation_that_does_not_fit_the_status_is_refused_and_changes_nothing()
    {
        Room room = new Room(101, RoomType.Single, occupied: false);

        Assert.Throws<InvalidRoomStateException>(() => room.CheckOutGuest(Robert, Now));
        Assert.Throws<InvalidRoomStateException>(() => room.StartCleaning(Anna, Now));
        Assert.Throws<InvalidRoomStateException>(() => room.Approve(Irena, Checklist(), null, Now));

        Assert.Equal(RoomStatus.Ready, room.Status);
        Assert.Empty(room.History);
    }

    [Fact]
    public void Only_the_assigned_housekeeper_can_clean_the_room()
    {
        Room unassigned = DirtyRoom(101);
        Room annasRoom = AssignedRoom(102, Anna);

        Assert.Throws<AccessDeniedException>(() => unassigned.StartCleaning(Anna, Now));
        Assert.Throws<AccessDeniedException>(() => annasRoom.StartCleaning(Beata, Now));
        Assert.Equal(RoomStatus.Dirty, annasRoom.Status);
    }

    [Fact]
    public void A_rejected_room_goes_back_to_the_same_housekeeper_as_a_shorter_task()
    {
        Room room = CleanedRoom(101, Anna);
        CleaningTask rejected = room.OpenTask!;

        CleaningTask rework = room.Reject(Irena, Checklist(InspectionCriterion.Bathroom), "Stained mirror", null, Now.AddMinutes(45));

        Assert.Equal(RoomStatus.NeedsRecleaning, room.Status);
        Assert.False(rejected.IsOpen);
        Assert.False(rejected.Inspection!.Approved);
        Assert.Same(rework, room.OpenTask);
        Assert.True(rework.IsRework);
        Assert.Equal(Anna, rework.Housekeeper);
        Assert.True(rework.Estimate < rejected.Estimate);
        Assert.Contains("Stained mirror", rework.ReworkReason);
        Assert.Contains("Bathroom", rework.ReworkReason);
    }

    [Fact]
    public void An_inspection_must_follow_the_checklist_rules()
    {
        Room room = CleanedRoom(101, Anna);

        // Approving needs every point passed.
        Assert.Throws<BusinessRuleException>(
            () => room.Approve(Irena, Checklist(InspectionCriterion.Floors), null, Now));

        // Sending back needs a failed point and a justification.
        Assert.Throws<BusinessRuleException>(
            () => room.Reject(Irena, Checklist(), "Dust", null, Now));
        Assert.Throws<BusinessRuleException>(
            () => room.Reject(Irena, Checklist(InspectionCriterion.Floors), "  ", null, Now));

        // The checklist must be complete.
        List<ChecklistItem> incomplete = Checklist();
        incomplete.RemoveAt(0);
        Assert.Throws<BusinessRuleException>(() => room.Approve(Irena, incomplete, null, Now));

        Assert.Equal(RoomStatus.AwaitingInspection, room.Status);
    }

    [Fact]
    public void An_urgent_request_raises_the_priority_and_sets_the_deadline()
    {
        Room room = DirtyRoom(101);
        DateTime neededBy = Now.AddMinutes(45);

        room.RequestUrgentPreparation(neededBy, "Early arrival", Robert, Now);

        Assert.Equal(TaskPriority.Urgent, room.OpenTask!.Priority);
        Assert.Equal(neededBy, room.PlannedCheckInAt);
    }

    [Fact]
    public void An_urgent_request_needs_a_reason_a_future_time_and_a_cleaning_under_way()
    {
        Room dirty = DirtyRoom(101);
        Room ready = new Room(102, RoomType.Single, occupied: false);

        Assert.Throws<BusinessRuleException>(() => dirty.RequestUrgentPreparation(Now.AddHours(1), "", Robert, Now));
        Assert.Throws<BusinessRuleException>(() => dirty.RequestUrgentPreparation(Now.AddHours(-1), "Early arrival", Robert, Now));
        Assert.Throws<InvalidRoomStateException>(() => ready.RequestUrgentPreparation(Now.AddHours(1), "Early arrival", Robert, Now));
    }

    [Fact]
    public void The_manager_can_change_the_priority_and_reassign_while_the_room_waits()
    {
        Room room = AssignedRoom(101, Anna);

        room.ChangePriority(TaskPriority.Elevated, Marta, Now);
        room.AssignCleaning(Beata, Marta, Now);

        Assert.Equal(TaskPriority.Elevated, room.OpenTask!.Priority);
        Assert.Equal(Beata, room.OpenTask.Housekeeper);
        Assert.Throws<BusinessRuleException>(() => room.ChangePriority(TaskPriority.Elevated, Marta, Now));
        Assert.Throws<BusinessRuleException>(() => room.AssignCleaning(Beata, Marta, Now));

        // Once cleaning has started the housekeeper cannot be changed any more.
        room.StartCleaning(Beata, Now);
        Assert.Throws<InvalidRoomStateException>(() => room.AssignCleaning(Anna, Marta, Now));
        Assert.Throws<InvalidRoomStateException>(() => room.UnassignCleaning(Marta, Now));
    }

    [Fact]
    public void Checking_in_clears_the_planned_check_in()
    {
        Room room = new Room(101, RoomType.Single, occupied: false);
        room.PlanCheckIn(Now.AddHours(2), Robert, Now);

        room.CheckInGuest(Robert, Now.AddHours(2));

        Assert.Null(room.PlannedCheckInAt);
    }
}
