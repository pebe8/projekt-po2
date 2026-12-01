using HotelRoomManager.Model;

namespace HotelRoomManager.Tests;

/// <summary>Employees, rooms and checklists shared by the tests.</summary>
public static class TestData
{
    public static readonly DateTime Now = new DateTime(2026, 5, 4, 10, 0, 0);

    public static readonly Manager Marta = new Manager("Marta", "Nowak", "marta", "hash");
    public static readonly Receptionist Robert = new Receptionist("Robert", "Zielinski", "robert", "hash");
    public static readonly Inspector Irena = new Inspector("Irena", "Lewandowska", "irena", "hash");
    public static readonly Housekeeper Anna = new Housekeeper("Anna", "Kowalska", "anna", "hash");
    public static readonly Housekeeper Beata = new Housekeeper("Beata", "Wisniewska", "beata", "hash");

    /// <summary>A double room whose guest has just checked out.</summary>
    public static Room DirtyRoom(int number)
    {
        Room room = new Room(number, RoomType.Double, occupied: true);
        room.CheckOutGuest(Robert, Now);
        return room;
    }

    /// <summary>A dirty room already assigned to the housekeeper.</summary>
    public static Room AssignedRoom(int number, Housekeeper housekeeper)
    {
        Room room = DirtyRoom(number);
        room.AssignCleaning(housekeeper, Marta, Now);
        return room;
    }

    /// <summary>A room cleaned by the housekeeper and waiting for the inspector.</summary>
    public static Room CleanedRoom(int number, Housekeeper housekeeper)
    {
        Room room = AssignedRoom(number, housekeeper);
        room.StartCleaning(housekeeper, Now);
        room.FinishCleaning(housekeeper, Now.AddMinutes(30));
        return room;
    }

    /// <summary>A full checklist where everything passed except the given points.</summary>
    public static List<ChecklistItem> Checklist(params InspectionCriterion[] failed)
    {
        return Enum.GetValues<InspectionCriterion>()
            .Select(criterion => new ChecklistItem(criterion, !failed.Contains(criterion)))
            .ToList();
    }
}
