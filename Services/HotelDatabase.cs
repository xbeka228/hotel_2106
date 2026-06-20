using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;
using HotelBookingAvalonia.Models;

namespace HotelBookingAvalonia.Services;

public sealed class HotelDatabase
{
    private readonly string connectionString;

    public HotelDatabase()
    {
        var dbPath = Path.Combine(AppContext.BaseDirectory, "hotel_booking.db");
        connectionString = new SqliteConnectionStringBuilder { DataSource = dbPath }.ToString();
        Initialize();
    }

    public IReadOnlyList<RoomClass> LoadRooms()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id, Name, Description, ImagePath, Area, Capacity, Amenities, PricePerNight
            FROM RoomClasses
            ORDER BY Id;
            """;

        using var reader = command.ExecuteReader();
        var rooms = new List<RoomClass>();
        while (reader.Read())
        {
            rooms.Add(new RoomClass
            {
                Id = reader.GetInt32(0),
                Name = reader.GetString(1),
                Description = reader.GetString(2),
                ImagePath = reader.GetString(3),
                Area = reader.GetString(4),
                Capacity = reader.GetString(5),
                Amenities = reader.GetString(6),
                PricePerNight = reader.GetDecimal(7)
            });
        }

        return rooms;
    }

    public IReadOnlyList<BookingRecord> LoadBookings()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id, GuestName, Phone, RoomClass, CheckInDate, Nights, Guests, TotalPrice, Status
            FROM Bookings
            ORDER BY Id DESC;
            """;

        using var reader = command.ExecuteReader();
        var bookings = new List<BookingRecord>();
        while (reader.Read())
        {
            bookings.Add(new BookingRecord
            {
                Id = reader.GetInt32(0),
                GuestName = reader.GetString(1),
                Phone = SanitizePhone(reader.GetString(2)),
                RoomClass = reader.GetString(3),
                CheckInDate = DateTimeOffset.Parse(reader.GetString(4)),
                Nights = reader.GetInt32(5),
                Guests = reader.GetInt32(6),
                TotalPrice = reader.GetDecimal(7),
                Status = reader.GetString(8)
            });
        }

        return bookings;
    }

    public AppUser? Authenticate(string login, string password, string role)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Login, Role
            FROM Users
            WHERE Login = $login AND PasswordHash = $passwordHash AND Role = $role;
            """;
        command.Parameters.AddWithValue("$login", login.Trim());
        command.Parameters.AddWithValue("$passwordHash", HashPassword(password));
        command.Parameters.AddWithValue("$role", role);

        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return new AppUser
        {
            Login = reader.GetString(0),
            Role = reader.GetString(1)
        };
    }

    public int AddBooking(BookingRecord booking)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Bookings (GuestName, Phone, RoomClass, CheckInDate, Nights, Guests, TotalPrice, Status)
            VALUES ($guestName, $phone, $roomClass, $checkInDate, $nights, $guests, $totalPrice, $status);
            SELECT last_insert_rowid();
            """;
        AddBookingParameters(command, booking);

        return Convert.ToInt32(command.ExecuteScalar());
    }

    public void UpdateBooking(BookingRecord booking)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE Bookings
            SET GuestName = $guestName,
                Phone = $phone,
                RoomClass = $roomClass,
                CheckInDate = $checkInDate,
                Nights = $nights,
                Guests = $guests,
                TotalPrice = $totalPrice,
                Status = $status
            WHERE Id = $id;
            """;
        command.Parameters.AddWithValue("$id", booking.Id);
        AddBookingParameters(command, booking);
        command.ExecuteNonQuery();
    }

    public void UpdateRoom(RoomClass room)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE RoomClasses
            SET Name = $name,
                Description = $description,
                ImagePath = $imagePath,
                Area = $area,
                Capacity = $capacity,
                Amenities = $amenities,
                PricePerNight = $pricePerNight
            WHERE Id = $id;
            """;
        command.Parameters.AddWithValue("$id", room.Id);
        command.Parameters.AddWithValue("$name", room.Name);
        command.Parameters.AddWithValue("$description", room.Description);
        command.Parameters.AddWithValue("$imagePath", room.ImagePath);
        command.Parameters.AddWithValue("$area", room.Area);
        command.Parameters.AddWithValue("$capacity", room.Capacity);
        command.Parameters.AddWithValue("$amenities", room.Amenities);
        command.Parameters.AddWithValue("$pricePerNight", room.PricePerNight);
        command.ExecuteNonQuery();
    }

    private void Initialize()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS RoomClasses (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Description TEXT NOT NULL,
                ImagePath TEXT NOT NULL,
                Area TEXT NOT NULL,
                Capacity TEXT NOT NULL,
                Amenities TEXT NOT NULL,
                PricePerNight REAL NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Bookings (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                GuestName TEXT NOT NULL,
                Phone TEXT NOT NULL,
                RoomClass TEXT NOT NULL,
                CheckInDate TEXT NOT NULL,
                Nights INTEGER NOT NULL,
                Guests INTEGER NOT NULL,
                TotalPrice REAL NOT NULL,
                Status TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Users (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Login TEXT NOT NULL UNIQUE,
                PasswordHash TEXT NOT NULL,
                Role TEXT NOT NULL
            );
            """;
        command.ExecuteNonQuery();

        SeedRooms(connection);
        SeedBookings(connection);
        SeedUsers(connection);
    }

    private static void SeedRooms(SqliteConnection connection)
    {
        if (GetCount(connection, "RoomClasses") > 0)
        {
            return;
        }

        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO RoomClasses (Name, Description, ImagePath, Area, Capacity, Amenities, PricePerNight) VALUES
            ('Стандарт', 'Уютный номер для короткой поездки: рабочее место, душ, Wi-Fi и все базовые удобства.', 'avares://HotelBookingAvalonia/Assets/Rooms/standard.png', '22 м²', '1-2 гостя', 'Wi-Fi, TV, душ, завтрак', 18000),
            ('Комфорт', 'Больше пространства, мягкая зона отдыха и улучшенная комплектация для семей и командировок.', 'avares://HotelBookingAvalonia/Assets/Rooms/comfort.png', '34 м²', '2-3 гостя', 'Wi-Fi, TV, диван, мини-бар, завтрак', 29000),
            ('Люкс', 'Премиальный номер с гостиной зоной, видом на город и расширенным сервисом комплекса.', 'avares://HotelBookingAvalonia/Assets/Rooms/luxe.png', '52 м²', '2-4 гостя', 'King bed, lounge, мини-бар, room service', 48000);
            """;
        command.ExecuteNonQuery();
    }

    private static void SeedBookings(SqliteConnection connection)
    {
        if (GetCount(connection, "Bookings") > 0)
        {
            return;
        }

        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Bookings (GuestName, Phone, RoomClass, CheckInDate, Nights, Guests, TotalPrice, Status) VALUES
            ('Айдана С.', '77012451890', 'Комфорт', $firstDate, 2, 2, 58000, 'Подтверждена'),
            ('Руслан К.', '77773104420', 'Стандарт', $secondDate, 1, 1, 18000, 'Новая');
            """;
        command.Parameters.AddWithValue("$firstDate", Today.AddDays(1).ToString("O"));
        command.Parameters.AddWithValue("$secondDate", Today.AddDays(3).ToString("O"));
        command.ExecuteNonQuery();
    }

    private static void SeedUsers(SqliteConnection connection)
    {
        if (GetCount(connection, "Users") > 0)
        {
            return;
        }

        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Users (Login, PasswordHash, Role) VALUES
            ('admin', $adminPassword, 'Админ'),
            ('staff', $staffPassword, 'Персонал');
            """;
        command.Parameters.AddWithValue("$adminPassword", HashPassword("admin123"));
        command.Parameters.AddWithValue("$staffPassword", HashPassword("staff123"));
        command.ExecuteNonQuery();
    }

    private static int GetCount(SqliteConnection connection, string tableName)
    {
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT COUNT(*) FROM {tableName};";
        return Convert.ToInt32(command.ExecuteScalar());
    }

    private SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection(connectionString);
        connection.Open();
        return connection;
    }

    private static void AddBookingParameters(SqliteCommand command, BookingRecord booking)
    {
        command.Parameters.AddWithValue("$guestName", booking.GuestName);
        command.Parameters.AddWithValue("$phone", SanitizePhone(booking.Phone));
        command.Parameters.AddWithValue("$roomClass", booking.RoomClass);
        command.Parameters.AddWithValue("$checkInDate", booking.CheckInDate.ToString("O"));
        command.Parameters.AddWithValue("$nights", booking.Nights);
        command.Parameters.AddWithValue("$guests", booking.Guests);
        command.Parameters.AddWithValue("$totalPrice", booking.TotalPrice);
        command.Parameters.AddWithValue("$status", booking.Status);
    }

    private static string HashPassword(string password)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
        return Convert.ToHexString(bytes);
    }

    private static string SanitizePhone(string value)
    {
        return new string((value ?? "").Where(char.IsDigit).Take(13).ToArray());
    }

    private static DateTimeOffset Today => new(DateTime.Today);
}
