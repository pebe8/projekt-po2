namespace HotelRoomManager.Model;

/// <summary>
/// A member of staff who can sign in. What an employee may do depends on the subclass:
/// the methods of <see cref="Room"/> take the exact kind of employee they need.
/// </summary>
public abstract class Employee
{
    public int Id { get; private set; }

    public string FirstName { get; private set; } = "";

    public string LastName { get; private set; } = "";

    public string Login { get; private set; } = "";

    public string PasswordHash { get; private set; } = "";

    public string FullName => FirstName + " " + LastName;

    /// <summary>The name of the role shown in the window; every subclass gives its own.</summary>
    public abstract string RoleName { get; }

    protected Employee(string firstName, string lastName, string login, string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
        {
            throw new ArgumentException("An employee needs a first and a last name.");
        }

        if (string.IsNullOrWhiteSpace(login))
        {
            throw new ArgumentException("An employee needs a login.");
        }

        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        Login = login.Trim().ToLower();
        PasswordHash = passwordHash;
    }

    /// <summary>Used only by Entity Framework when it reads an employee from the database.</summary>
    protected Employee()
    {
    }
}

/// <summary>Assigns rooms to housekeepers, sets priorities and plans the order of work.</summary>
public class Manager : Employee
{
    public Manager(string firstName, string lastName, string login, string passwordHash)
        : base(firstName, lastName, login, passwordHash)
    {
    }

    private Manager()
    {
    }

    public override string RoleName => "Floor manager";
}

/// <summary>Cleans the rooms assigned to them, one at a time.</summary>
public class Housekeeper : Employee
{
    public const int StandardDailyMinutes = 8 * 60;

    /// <summary>How much cleaning this person does in a day; stored in the database as minutes.</summary>
    public int DailyCapacityMinutes { get; private set; }

    public Workload DailyCapacity => new Workload(DailyCapacityMinutes);

    public Housekeeper(string firstName, string lastName, string login, string passwordHash,
        int dailyCapacityMinutes = StandardDailyMinutes)
        : base(firstName, lastName, login, passwordHash)
    {
        if (dailyCapacityMinutes <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(dailyCapacityMinutes), "The daily capacity must be positive.");
        }

        DailyCapacityMinutes = dailyCapacityMinutes;
    }

    private Housekeeper()
    {
    }

    public override string RoleName => "Housekeeper";
}

/// <summary>Checks cleaned rooms and approves them or sends them back.</summary>
public class Inspector : Employee
{
    public Inspector(string firstName, string lastName, string login, string passwordHash)
        : base(firstName, lastName, login, passwordHash)
    {
    }

    private Inspector()
    {
    }

    public override string RoleName => "Quality inspector";
}

/// <summary>Checks guests in and out and tells housekeeping when a room is needed.</summary>
public class Receptionist : Employee
{
    public Receptionist(string firstName, string lastName, string login, string passwordHash)
        : base(firstName, lastName, login, passwordHash)
    {
    }

    private Receptionist()
    {
    }

    public override string RoleName => "Receptionist";
}
