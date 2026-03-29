namespace CinemaMini.Mvc.Models;

public sealed class Ticket
{
    public int Id { get; set; }
    public string TicketCode { get; set; } = string.Empty;
    public int ShowtimeId { get; set; }
    public string SeatCode { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string? CustomerEmail { get; set; }
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
    public TicketStatus Status { get; set; } = TicketStatus.Paid;
    public int SoldByUserId { get; set; }
    public decimal Amount { get; set; }
    public DateTime SoldAtUtc { get; set; }
}
