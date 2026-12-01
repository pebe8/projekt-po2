using HotelRoomManager.Model;
using HotelRoomManager.Services;
using HotelRoomManager.UI;
using Xunit;

namespace HotelRoomManager.Tests;

public class SmallTypesTests
{
    [Fact]
    public void Workload_operators_do_the_arithmetic()
    {
        Workload half = new Workload(30);
        Workload full = new Workload(60);

        Assert.Equal(new Workload(90), half + full);
        Assert.Equal(new Workload(30), full - half);
        Assert.Equal(Workload.Zero, half - full);                  // never below zero
        Assert.Equal(0.5, half / full);
        Assert.True(half < full);
        Assert.True(full > half);
        Assert.True(half == new Workload(30));
        Assert.True(half != full);
        Assert.Equal(new DateTime(2026, 5, 4, 10, 30, 0), new DateTime(2026, 5, 4, 10, 0, 0) + half);
    }

    [Fact]
    public void Workload_is_never_negative_and_prints_hours_and_minutes()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Workload(-1));
        Assert.Equal("45 min", new Workload(45).ToString());
        Assert.Equal("1 h 05 min", new Workload(65).ToString());
    }

    [Fact]
    public void Enum_labels_are_read_from_the_attribute()
    {
        Assert.Equal("Needs cleaning", EnumLabels.Get(RoomStatus.Dirty));
        Assert.Equal("Bed and linen", EnumLabels.Get(InspectionCriterion.Bedding));
        Assert.Equal("Urgent", EnumLabels.Get(TaskPriority.Urgent));

        // A value without a [Label] falls back to its name.
        Assert.Equal("Monday", EnumLabels.Get(DayOfWeek.Monday));
    }

    [Fact]
    public void A_password_matches_only_its_own_hash()
    {
        string hash = PasswordHasher.Hash("hotel123");

        Assert.True(PasswordHasher.Verify("hotel123", hash));
        Assert.False(PasswordHasher.Verify("hotel124", hash));
        Assert.NotEqual(hash, PasswordHasher.Hash("hotel123"));    // a new salt every time
        Assert.DoesNotContain("hotel123", hash);
    }

    [Fact]
    public void Cleaning_norms_depend_on_the_room_type_and_rework_is_shorter()
    {
        foreach (RoomType type in Enum.GetValues<RoomType>())
        {
            Assert.True(CleaningNorms.ForRework(type) < CleaningNorms.For(type));
        }

        Assert.True(CleaningNorms.For(RoomType.Single) < CleaningNorms.For(RoomType.Suite));
    }

    [Fact]
    public void An_option_shows_its_label()
    {
        Option<TaskPriority> option = new Option<TaskPriority>(TaskPriority.Urgent, "Urgent");

        Assert.Equal(TaskPriority.Urgent, option.Value);
        Assert.Equal("Urgent", option.ToString());
    }

    [Fact]
    public void Employees_need_a_name_and_know_their_role()
    {
        Employee manager = new Manager("Marta", "Nowak", " MARTA ", "hash");

        Assert.Equal("Marta Nowak", manager.FullName);
        Assert.Equal("marta", manager.Login);
        Assert.Equal("Floor manager", manager.RoleName);
        Assert.Throws<ArgumentException>(() => new Housekeeper("", "Kowalska", "anna", "hash"));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Housekeeper("Anna", "Kowalska", "anna", "hash", 0));
    }
}
