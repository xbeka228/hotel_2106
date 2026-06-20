using System;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace HotelBookingAvalonia.Models;

public sealed class RoomClass
{
    private Bitmap? image;

    public int Id { get; set; }
    public required string Name { get; set; }
    public required string Description { get; set; }
    public required string ImagePath { get; set; }
    public required string Area { get; set; }
    public required string Capacity { get; set; }
    public required string Amenities { get; set; }
    public decimal PricePerNight { get; set; }

    public string PriceText => $"{PricePerNight:N0} ₸ / ночь";

    public Bitmap? Image => image ??= LoadImage(ImagePath);

    private static Bitmap? LoadImage(string imagePath)
    {
        try
        {
            return new Bitmap(AssetLoader.Open(new Uri(imagePath)));
        }
        catch
        {
            return new Bitmap(AssetLoader.Open(new Uri("avares://HotelBookingAvalonia/Assets/Rooms/standard.png")));
        }
    }
}
