namespace CinemaMini.Mvc.Models;

public sealed class AppState
{
    public int NextMovieId { get; set; } = 1;
    public int NextRoomId { get; set; } = 1;
    public int NextShowtimeId { get; set; } = 1;
    public int NextTicketId { get; set; } = 1;
    public int NextLogId { get; set; } = 1;
    public List<UserAccount> Users { get; set; } = [];
    public List<Movie> Movies { get; set; } = [];
    public List<Room> Rooms { get; set; } = [];
    public List<Showtime> Showtimes { get; set; } = [];
    public List<Ticket> Tickets { get; set; } = [];
    public List<ActivityLog> ActivityLogs { get; set; } = [];
}
