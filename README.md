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
