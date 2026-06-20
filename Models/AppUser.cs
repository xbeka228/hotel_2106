namespace HotelBookingAvalonia.Models;

public sealed class AppUser
{
    public required string Login { get; init; }
    public required string Role { get; init; }
}
