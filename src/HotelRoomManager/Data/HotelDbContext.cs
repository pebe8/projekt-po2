using HotelRoomManager.Model;
using Microsoft.EntityFrameworkCore;

namespace HotelRoomManager.Data;

/// <summary>The connection to the SQLite database. Entity Framework maps the classes below to tables.</summary>
public class HotelDbContext : DbContext
{
    private readonly string databasePath;

    public DbSet<Employee> Employees => Set<Employee>();

    public DbSet<Room> Rooms => Set<Room>();

    public HotelDbContext(string databasePath)
    {
        this.databasePath = databasePath;
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSqlite($"Data Source={databasePath}");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // All kinds of employee are stored in one table; a "Discriminator" column tells them apart.
        modelBuilder.Entity<Manager>();
        modelBuilder.Entity<Housekeeper>();
        modelBuilder.Entity<Inspector>();
        modelBuilder.Entity<Receptionist>();

        // The other tables (cleaning tasks, inspections, checklist items, history)
        // are found automatically through the properties of Room.
    }
}
