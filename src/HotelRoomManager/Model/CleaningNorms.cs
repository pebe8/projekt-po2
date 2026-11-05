namespace HotelRoomManager.Model;

/// <summary>The hotel's standard cleaning times, used to estimate when a room will be done.</summary>
public static class CleaningNorms
{
    /// <summary>A full clean after a guest has checked out.</summary>
    public static Workload For(RoomType type)
    {
        switch (type)
        {
            case RoomType.Single: return new Workload(25);
            case RoomType.Double: return new Workload(35);
            default: return new Workload(50);
        }
    }

    /// <summary>Putting right what an inspection found; shorter than a full clean.</summary>
    public static Workload ForRework(RoomType type)
    {
        switch (type)
        {
            case RoomType.Single: return new Workload(10);
            case RoomType.Double: return new Workload(15);
            default: return new Workload(25);
        }
    }
}
