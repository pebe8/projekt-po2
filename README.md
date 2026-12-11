# HotelRoom Manager

A Windows desktop application that organises hotel room cleaning: the front desk reports
departures and arrivals, the floor manager assigns and orders the work, housekeepers clean,
and a quality inspector releases each room before a guest can be checked in.

University project for the *Object-oriented programming* course. C# / .NET 10, WPF, SQLite,
Entity Framework Core.

## What it does

A room moves through one cycle, and every step is recorded in the operation history:

```
Occupied ──check out──▶ Needs cleaning ──start──▶ Cleaning in progress
                              ▲                              │
                              │ (as "Needs re-cleaning")   finish (hands the room over to quality control)
                              │                              ▼
                              └──────────reject───── Awaiting inspection ──approve──▶ Ready for check-in ──check in──▶ Occupied
```

| Role | Panel | What they can do |
|---|---|---|
| Receptionist | Front desk | See every room's status, housekeeper and expected end of cleaning; check guests out and in; set the planned check-in; request urgent preparation of a room |
| Floor manager | Rooms | Overview of all rooms with filters; assign, reassign and unassign housekeepers; set priorities |
| | Team and work order | Each housekeeper's load against their daily capacity; reorder a housekeeper's rooms by hand or by the hotel's order of work |
| | History | The operation log, optionally for one room |
| Housekeeper | My rooms | Today's rooms in working order with priority and expected end; start and finish cleaning (finishing hands the room over to quality control); see why a room was sent back |
| Quality inspector | Quality control | Rooms awaiting inspection; a five-point checklist; approve, or send back with a justification and notes |

Rules worth knowing:

- A housekeeper cleans one room at a time, and only rooms assigned to them.
- Selecting a room never starts anything; every change is an explicit button. Nothing is assigned automatically.
- Approval needs every checklist point ticked. Sending back needs at least one failed point and a justification.
- A rejected room goes back to the same housekeeper, ahead of their other rooms, as a shorter rework task.
- Order of work: re-cleaning first, then higher priority, then earlier planned check-in (none last), then older task.
  It places a room when it is assigned and when the manager presses *Sort by priority and check-in*;
  manual moves stand in between. A priority change (including an urgent request) re-places only that room.
- "At risk" means the forecast end of cleaning is after the planned check-in.

## Running it

Requirements: Windows 10/11 and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
git clone https://github.com/pebe8/projekt-po2.git
cd projekt-po2
dotnet run --project src/HotelRoomManager
```

The first start creates the database with a demo hotel (3 floors, 24 rooms, 7 employees).

| Login | Role |
|---|---|
| `robert` | Receptionist |
| `marta` | Floor manager |
| `anna`, `beata`, `celina`, `dorota` | Housekeepers |
| `irena` | Quality inspector |

The password for every demo account is `hotel123`. Use *Sign out* to switch roles.

A suggested walk-through: as `robert` check a guest out of room 102 → as `marta` assign it →
as the housekeeper start and finish it → as `irena` reject it once, then approve it →
as `robert` check the next guest in → as `marta` read the room's history.

### Data

- The database is a single file, `hotel.db`, created next to the program
  (with `dotnet run`: `src/HotelRoomManager/bin/Debug/net10.0-windows/hotel.db`).
- The demo times are relative to the moment the data was created, so on a later day they are in
  the past. *Reset demo data* on the sign-in screen replaces everything with fresh data.
- The tables are created from the classes on first start. After changing a class in `Model/`,
  delete `hotel.db` and start the program again.

### Running without the SDK ("remote" run)

Pushing a tag such as `v1.0.0` makes GitHub Actions publish a self-contained
`HotelRoomManager-v1.0.0-win-x64.zip` on the repository's *Releases* page. Download, unzip and
start `HotelRoomManager.exe`; nothing else needs to be installed. The same build can be made locally:

```powershell
dotnet publish src/HotelRoomManager -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

## Tests

```powershell
dotnet test
```

`tests/HotelRoomManager.Tests` checks the logic below the windows:

| File | What it covers |
|---|---|
| `RoomTests.cs` | The room cycle: allowed and refused operations, who may do what, inspection rules |
| `WorkQueueTests.cs` | The order of work, manual moves, the forecast and the "at risk" flag |
| `SmallTypesTests.cs` | `Workload` operators, enum labels, password hashing, cleaning norms |
| `HotelServiceTests.cs` | The whole application on a real SQLite file: demo data, sign-in, saving and reading back, reset |

## How the code is organised

One project, `src/HotelRoomManager`, with a folder for each of the three layers:

```
UI/         presentation   the windows and panels (XAML + code-behind)
Model/      business logic the classes of the hotel and their rules
Services/   business logic HotelService: every operation the windows can perform; PasswordHasher
Data/       data access    HotelDbContext (Entity Framework Core, SQLite) and the demo data
```

The windows never change a room directly and never touch the database. A click goes this way:

```
button handler in a panel  ->  HotelService.Assign(room, housekeeper, manager)
                                   room.AssignCleaning(...)    the Room checks the rules and writes history
                                   db.SaveChanges()            Entity Framework saves what changed
                           ->  the panel reloads its tables
```

Things worth knowing when reading the code:

- **`Model/Room.cs` is the heart.** `Status` can change only through its methods. Each method
  first checks that the operation is allowed, and takes the kind of employee who may do it
  (`room.Approve(Inspector by, ...)`), so a housekeeper cannot approve a room even by mistake.
- **A `CleaningTask` is one attempt at cleaning.** A rejected attempt is closed and a new, shorter
  re-cleaning task is created for the same housekeeper.
- **`Model/WorkQueue.cs`** arranges one housekeeper's waiting tasks and plans when each will end.
- **Errors are exceptions.** A broken rule throws a `HotelException`; `MainWindow.Run` catches it
  and shows the message in a red bar.
- **Panels are user controls** that implement `IPanel`; `MainWindow` picks the panels for the
  signed-in role and treats them all the same way.
- The code is synchronous and uses one `HotelDbContext` for the whole run of the program, which is
  enough for one user on one computer.

## The fourteen object-oriented topics

Where each qualifying topic of the course is used. Paths are relative to `src/HotelRoomManager/`.

| # | Topic | Where and why |
|---|---|---|
| 1 | Encapsulation | `Model/Room.cs`, `Model/CleaningTask.cs`, `Model/Inspection.cs`: all setters are private, the lists are private fields exposed read-only, and the state changes only through methods that check the rules first. |
| 2 | Constructors | Constructors that validate their arguments: `Room`, `Employee`, `Housekeeper`, `Workload`, `Inspection` (checks the whole checklist). `CleaningTask` has two constructors for two purposes (first cleaning / re-cleaning). Subclasses call the base constructor with `: base(...)`. Private parameterless constructors exist for Entity Framework. |
| 3 | Single inheritance | `Employee` → `Manager`, `Housekeeper`, `Inspector`, `Receptionist` (`Model/Employee.cs`); `HotelException` → `InvalidRoomStateException`, `BusinessRuleException`, `AccessDeniedException` (`Model/Exceptions.cs`); `HotelDbContext : DbContext`. |
| 4 | Multiple inheritance | C# does not allow a class to inherit from more than one class (see below). The closest mechanism, implementing several interfaces, is used in `Model/Workload.cs` (`IComparable<Workload>, IEquatable<Workload>`) and in every panel, which has a base class and an interface (`RoomsPanel : UserControl, IPanel`). |
| 5 | Interfaces | Our own `UI/IPanel.cs` (title + refresh), implemented by the six panels and used by `MainWindow`. Standard interfaces implemented by our types: `IComparable<CleaningTask>` (the order of work), `IComparable<Workload>`, `IEquatable<Workload>`, `IDisposable` (`HotelService`). |
| 6 | Abstract classes and methods | `Employee` is abstract with the abstract property `RoleName`; `HotelException` is abstract with the abstract property `Title`. Neither can be created directly; every subclass must provide the member. |
| 7 | Polymorphism and overriding | `MainWindow` keeps a `List<IPanel>` and calls `Refresh()` without knowing the concrete panel; it shows `employee.RoleName` and `exception.Title`, each overridden in the subclasses; `Workload.ToString()`, `Equals()` and `Option<T>.ToString()` override `object`'s methods; `HotelDbContext` overrides `OnConfiguring` and `OnModelCreating`. |
| 8 | Composition and aggregation | Composition: a `Room` creates and owns its `CleaningTask`s and `HistoryEntry`s, a task owns its `Inspection`, an inspection owns its `ChecklistItem`s. Aggregation: a task only refers to its `Housekeeper`, who exists independently; a `WorkQueue` arranges tasks that belong to rooms. |
| 9 | Anonymous functions | Every button handler passes the operation to `MainWindow.Run` as a lambda (`() => service.Assign(room, housekeeper, manager)`); LINQ lambdas in `Services/HotelService.cs` and the panels; `waiting.FindIndex(other => task.CompareTo(other) < 0)` in `WorkQueue.Place`. |
| 10 | Exceptions | Our own hierarchy in `Model/Exceptions.cs`, thrown by `Room`, `Inspection`, `WorkQueue` and `HotelService`; caught in one place, `MainWindow.Run`, and shown to the user; `App.xaml.cs` catches a failed start of the database and has a last-resort handler for unexpected errors. Standard exceptions (`ArgumentException`, `ArgumentOutOfRangeException`) guard the constructors. |
| 11 | Reflection | `Model/Labels.cs`: `EnumLabels.Get` reads our `[Label("...")]` attribute from an enum value with `typeof(TEnum).GetField(...)` and `GetCustomAttribute<LabelAttribute>()`. All status, priority and operation names on screen come from it. |
| 12 | Operator overloading | `Model/Workload.cs`: `+`, `-`, `<`, `>`, `==`, `!=`, `Workload / Workload` (load compared to capacity) and `DateTime + Workload` (expected end), used by `WorkQueue.Forecast`, `WorkQueue.Remaining` and `HousekeeperRow`. |
| 13 | Static members | Static classes `CleaningNorms`, `EnumLabels`, `PasswordHasher`, `DemoData`; the static field `Workload.Zero`; constants `Housekeeper.StandardDailyMinutes`, `DemoData.Password`; static factory methods `Badge.For(...)`. |
| 14 | Generics | Our generic class `UI/Option.cs` (`Option<T>`, a drop-down entry used with statuses, priorities and housekeepers); the generic methods `EnumLabels.Get<TEnum>() where TEnum : struct, Enum` and `HotelService.GetEmployees<T>() where T : Employee`. |

### Why there is no multiple class inheritance

C# deliberately supports single inheritance of classes only: a class has exactly one base class,
which avoids the ambiguity of the "diamond" (two base classes providing the same member or state).
What a type can do many times over is implement interfaces. In this project every panel inherits
from WPF's `UserControl` and additionally implements `IPanel`, and `Workload` implements two
standard interfaces.

## Repository layout

```
src/HotelRoomManager/          the application (Model, Services, Data, UI)
tests/HotelRoomManager.Tests/  the tests
docs/report/sprawozdanie.tex   the course report (LaTeX, in Polish)
.github/workflows/ci.yml       build, test and release
```
