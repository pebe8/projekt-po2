namespace HotelRoomManager.Model;

/// <summary>An amount of cleaning work in whole minutes. Never negative.</summary>
public struct Workload : IComparable<Workload>, IEquatable<Workload>
{
    public static readonly Workload Zero = new Workload(0);

    public int Minutes { get; }

    public Workload(int minutes)
    {
        if (minutes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(minutes), "Workload cannot be negative.");
        }

        Minutes = minutes;
    }

    public static Workload operator +(Workload left, Workload right)
    {
        return new Workload(left.Minutes + right.Minutes);
    }

    /// <summary>What is left of the work; never below zero.</summary>
    public static Workload operator -(Workload left, Workload right)
    {
        return new Workload(Math.Max(0, left.Minutes - right.Minutes));
    }

    /// <summary>How big the work is compared to the capacity (1.0 means exactly full).</summary>
    public static double operator /(Workload work, Workload capacity)
    {
        return (double)work.Minutes / capacity.Minutes;
    }

    /// <summary>The moment the work ends when it starts at the given time.</summary>
    public static DateTime operator +(DateTime start, Workload work)
    {
        return start.AddMinutes(work.Minutes);
    }

    public static bool operator <(Workload left, Workload right) => left.Minutes < right.Minutes;

    public static bool operator >(Workload left, Workload right) => left.Minutes > right.Minutes;

    public static bool operator ==(Workload left, Workload right) => left.Minutes == right.Minutes;

    public static bool operator !=(Workload left, Workload right) => left.Minutes != right.Minutes;

    public int CompareTo(Workload other) => Minutes.CompareTo(other.Minutes);

    public bool Equals(Workload other) => Minutes == other.Minutes;

    public override bool Equals(object? obj) => obj is Workload other && Equals(other);

    public override int GetHashCode() => Minutes;

    public override string ToString()
    {
        if (Minutes < 60)
        {
            return $"{Minutes} min";
        }

        return $"{Minutes / 60} h {Minutes % 60:00} min";
    }
}
