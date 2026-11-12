namespace HotelRoomManager.Model;

public enum RoomType
{
    [Label("Single")]
    Single,

    [Label("Double")]
    Double,

    [Label("Suite")]
    Suite,
}

/// <summary>Where a room is on its way from "guest left" to "ready for the next guest".</summary>
public enum RoomStatus
{
    [Label("Occupied")]
    Occupied,

    [Label("Needs cleaning")]
    Dirty,

    [Label("Cleaning in progress")]
    Cleaning,

    [Label("Awaiting inspection")]
    AwaitingInspection,

    [Label("Needs re-cleaning")]
    NeedsRecleaning,

    [Label("Ready for check-in")]
    Ready,
}

/// <summary>How soon a room is needed. A higher value is more urgent.</summary>
public enum TaskPriority
{
    [Label("Standard")]
    Standard = 0,

    [Label("Elevated")]
    Elevated = 1,

    [Label("Urgent")]
    Urgent = 2,
}

/// <summary>The points every quality inspection checks.</summary>
public enum InspectionCriterion
{
    [Label("Bathroom")]
    Bathroom,

    [Label("Bed and linen")]
    Bedding,

    [Label("Floors and surfaces")]
    Floors,

    [Label("Amenities and minibar")]
    Amenities,

    [Label("Overall condition")]
    OverallCondition,
}

/// <summary>The kinds of operations written to the history.</summary>
public enum OperationType
{
    [Label("Guest checked out")]
    GuestCheckedOut,

    [Label("Guest checked in")]
    GuestCheckedIn,

    [Label("Check-in planned")]
    CheckInPlanned,

    [Label("Urgent preparation requested")]
    UrgentPreparationRequested,

    [Label("Housekeeper assigned")]
    TaskAssigned,

    [Label("Housekeeper unassigned")]
    TaskUnassigned,

    [Label("Priority changed")]
    PriorityChanged,

    [Label("Cleaning started")]
    CleaningStarted,

    [Label("Cleaning finished")]
    CleaningFinished,

    [Label("Inspection passed")]
    InspectionApproved,

    [Label("Inspection failed")]
    InspectionRejected,
}
