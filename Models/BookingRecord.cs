using System;

namespace HotelBookingAvalonia.Models;

public sealed class BookingRecord
{
    public int Id { get; set; }
    public required string GuestName { get; set; }
    public required string Phone { get; set; }
    public required string RoomClass { get; set; }
    public DateTimeOffset CheckInDate { get; set; }
    public int Nights { get; set; }
    public int Guests { get; set; }
    public decimal TotalPrice { get; set; }
    public string Status { get; set; } = "Новая";

    public string DatesText => $"{CheckInDate:dd.MM.yyyy} • {Nights} ноч.";
    public string GuestsText => $"{Guests} гост.";
    public string TotalText => $"{TotalPrice:N0} ₸";
}
