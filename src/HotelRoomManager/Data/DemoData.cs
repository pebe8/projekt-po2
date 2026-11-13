using HotelRoomManager.Model;
using HotelRoomManager.Services;

namespace HotelRoomManager.Data;

/// <summary>
/// Fills an empty database with a small hotel in the middle of its day: three floors of eight
/// rooms and a team of seven, with rooms in every status. Everything is done with the same
/// methods of <see cref="Room"/> the application uses, so the data obeys the rules and has a history.
/// </summary>
public static class DemoData
{
    /// <summary>Every demo account signs in with this password.</summary>
    public const string Password = "hotel123";

    public static void Fill(HotelDbContext db)
    {
        string hash = PasswordHasher.Hash(Password);

        Manager marta = new Manager("Marta", "Nowak", "marta", hash);
        Receptionist robert = new Receptionist("Robert", "Zielinski", "robert", hash);
        Inspector irena = new Inspector("Irena", "Lewandowska", "irena", hash);
        Housekeeper anna = new Housekeeper("Anna", "Kowalska", "anna", hash);
        Housekeeper beata = new Housekeeper("Beata", "Wisniewska", "beata", hash);
        Housekeeper celina = new Housekeeper("Celina", "Wojcik", "celina", hash);
        Housekeeper dorota = new Housekeeper("Dorota", "Kaminska", "dorota", hash, 4 * 60);
        Housekeeper[] housekeepers = { anna, beata, celina, dorota };

        // Rooms where a guest is staying now, and rooms whose guest left this morning.
        int[] occupiedNow = { 102, 202, 203, 301, 302, 307 };
        int[] checkedOutToday = { 103, 104, 105, 106, 107, 108, 204, 205, 206, 207, 208, 303, 305, 306, 308 };

        List<Room> rooms = new List<Room>();
        for (int floor = 1; floor <= 3; floor++)
        {
            for (int position = 1; position <= 8; position++)
            {
                int number = floor * 100 + position;
                RoomType type = position <= 2 ? RoomType.Single : position <= 6 ? RoomType.Double : RoomType.Suite;
                bool occupied = occupiedNow.Contains(number) || checkedOutToday.Contains(number);
                rooms.Add(new Room(number, type, occupied));
            }
        }

        // Small helpers that keep the script below short.
        DateTime now = DateTime.Now;
        Room Find(int number) => rooms.First(room => room.Number == number);
        DateTime Ago(int minutes) => now.AddMinutes(-minutes);
        DateTime In(int minutes) => now.AddMinutes(minutes);

        void Assign(int number, Housekeeper housekeeper)
        {
            Find(number).AssignCleaning(housekeeper, marta, Ago(200));
        }

        void Clean(int number, Housekeeper housekeeper, int startedAgo, int finishedAgo)
        {
            Assign(number, housekeeper);
            Find(number).StartCleaning(housekeeper, Ago(startedAgo));
            Find(number).FinishCleaning(housekeeper, Ago(finishedAgo));
        }

        List<ChecklistItem> Checklist(InspectionCriterion? failed)
        {
            return Enum.GetValues<InspectionCriterion>()
                .Select(criterion => new ChecklistItem(criterion, criterion != failed))
                .ToList();
        }

        // This morning the guests left, one after another.
        foreach (int number in checkedOutToday)
        {
            Find(number).CheckOutGuest(robert, Ago(240 - number % 100 * 3));
        }

        // Floor 1: rooms at every step of the cycle.
        Find(103).PlanCheckIn(In(180), robert, Ago(210));
        Assign(104, anna);
        Assign(105, anna);
        Find(105).StartCleaning(anna, Ago(10));
        Clean(106, beata, 45, 8);
        Clean(107, beata, 95, 60);
        Clean(108, celina, 120, 80);
        Find(108).Reject(irena, Checklist(InspectionCriterion.Bathroom),
            "Bathroom mirror and tap are stained", "Please also replace the bath mat.", Ago(30));

        // Floor 2: deadlines and priorities.
        Find(201).PlanCheckIn(In(120), robert, Ago(210));
        Find(204).PlanCheckIn(In(240), robert, Ago(210));
        Find(204).RequestUrgentPreparation(In(25), "Guest arrives earlier than booked", robert, Ago(5));
        Find(205).PlanCheckIn(In(90), robert, Ago(210));
        Find(205).ChangePriority(TaskPriority.Elevated, marta, Ago(205));
        Assign(205, beata);
        Assign(206, beata);
        Find(207).PlanCheckIn(In(60), robert, Ago(210));
        Clean(207, celina, 170, 130);
        Find(208).PlanCheckIn(In(240), robert, Ago(210));
        Assign(208, anna);

        // Floor 3: work nobody has picked up yet, and one room already through the whole cycle.
        Clean(303, dorota, 150, 120);
        Find(303).Approve(irena, Checklist(null), null, Ago(100));
        Assign(306, celina);
        Find(308).PlanCheckIn(In(300), robert, Ago(210));

        // Put every housekeeper's waiting rooms into the hotel's order of work.
        foreach (Housekeeper housekeeper in housekeepers)
        {
            new WorkQueue(housekeeper, rooms).Sort();
        }

        db.Employees.AddRange(marta, robert, irena, anna, beata, celina, dorota);
        db.Rooms.AddRange(rooms);
        db.SaveChanges();
    }
}
