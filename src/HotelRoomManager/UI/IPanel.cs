namespace HotelRoomManager.UI;

/// <summary>
/// What the main window needs from every panel, whichever role it is for:
/// a title for the menu and a way to load fresh data.
/// </summary>
public interface IPanel
{
    string Title { get; }

    void Refresh();
}
