using System;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelBookingAvalonia.Models;
using HotelBookingAvalonia.Services;

namespace HotelBookingAvalonia.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    private readonly HotelDatabase database = new();

    public ObservableCollection<RoomClass> RoomClasses { get; } = [];
    public ObservableCollection<BookingRecord> Bookings { get; } = [];
    public string[] BookingStatuses { get; } = ["Новая", "Подтверждена", "Заселен", "Завершена", "Отменена"];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsGuestView))]
    [NotifyPropertyChangedFor(nameof(IsStaffLoginView))]
    [NotifyPropertyChangedFor(nameof(IsAdminLoginView))]
    [NotifyPropertyChangedFor(nameof(IsStaffView))]
    [NotifyPropertyChangedFor(nameof(IsAdminView))]
    [NotifyPropertyChangedFor(nameof(CurrentRoleText))]
    [NotifyPropertyChangedFor(nameof(IsAuthenticated))]
    private string selectedRole = "Гость";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsStaffLoginView))]
    [NotifyPropertyChangedFor(nameof(IsAdminLoginView))]
    [NotifyPropertyChangedFor(nameof(IsStaffView))]
    [NotifyPropertyChangedFor(nameof(IsAdminView))]
    [NotifyPropertyChangedFor(nameof(CurrentRoleText))]
    [NotifyPropertyChangedFor(nameof(IsAuthenticated))]
    private AppUser? currentUser;

    [ObservableProperty]
    private string login = "";

    [ObservableProperty]
    private string password = "";

    [ObservableProperty]
    private string loginMessage = "Для персонала и администратора нужен логин и пароль.";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TotalPriceText))]
    private RoomClass? selectedRoom;

    [ObservableProperty]
    private RoomClass? selectedEditableRoom;

    [ObservableProperty]
    private BookingRecord? selectedBooking;

    [ObservableProperty]
    private string guestName = "";

    [ObservableProperty]
    private string phone = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TotalPriceText))]
    private DateTimeOffset? checkInDate = Today.AddDays(1);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TotalPriceText))]
    private int nights = 1;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TotalPriceText))]
    private int guests = 2;

    [ObservableProperty]
    private string bookingMessage = "Выберите класс номера и заполните данные гостя.";

    [ObservableProperty]
    private string staffMessage = "Выберите бронь, измените статус или контакты и нажмите «Сохранить».";

    [ObservableProperty]
    private string adminMessage = "Выберите класс номера и измените цену, описание или удобства.";

    public MainWindowViewModel()
    {
        ReloadData();
    }

    public bool IsGuestView => SelectedRole == "Гость";
    public bool IsStaffLoginView => SelectedRole == "Персонал" && CurrentUser?.Role != "Персонал";
    public bool IsAdminLoginView => SelectedRole == "Админ" && CurrentUser?.Role != "Админ";
    public bool IsStaffView => SelectedRole == "Персонал" && CurrentUser?.Role == "Персонал";
    public bool IsAdminView => SelectedRole == "Админ" && CurrentUser?.Role == "Админ";
    public bool IsAuthenticated => CurrentUser is not null;
    public string CurrentRoleText => CurrentUser is null ? "Гость" : $"{CurrentUser.Role}: {CurrentUser.Login}";

    public string TotalPriceText => $"{CalculateTotal():N0} ₸";
    public string BookingsCountText => Bookings.Count.ToString();
    public string RevenueText => $"{Bookings.Sum(booking => booking.TotalPrice):N0} ₸";
    public string OccupancyText => $"{Math.Min(96, 42 + Bookings.Count * 8)}%";
    public string AverageCheckText => Bookings.Count == 0 ? "0 ₸" : $"{Bookings.Average(booking => booking.TotalPrice):N0} ₸";

    [RelayCommand]
    private void SetRole(string role)
    {
        SelectedRole = role;
        Login = "";
        Password = "";
        LoginMessage = role == "Гость"
            ? "Гостевой режим открыт без пароля."
            : $"Вход для роли «{role}».";
    }

    [RelayCommand]
    private void LoginUser()
    {
        if (SelectedRole is not ("Персонал" or "Админ"))
        {
            LoginMessage = "Гость может бронировать номер без входа.";
            return;
        }

        var user = database.Authenticate(Login, Password, SelectedRole);
        if (user is null)
        {
            LoginMessage = "Неверный логин, пароль или роль.";
            return;
        }

        CurrentUser = user;
        Login = "";
        Password = "";
        LoginMessage = $"Вход выполнен: {user.Role}.";
    }

    [RelayCommand]
    private void Logout()
    {
        CurrentUser = null;
        SelectedRole = "Гость";
        LoginMessage = "Вы вышли из системы.";
    }

    [RelayCommand]
    private void IncreaseNights()
    {
        Nights = Math.Min(30, Nights + 1);
    }

    [RelayCommand]
    private void DecreaseNights()
    {
        Nights = Math.Max(1, Nights - 1);
    }

    [RelayCommand]
    private void IncreaseGuests()
    {
        Guests = Math.Min(6, Guests + 1);
    }

    [RelayCommand]
    private void DecreaseGuests()
    {
        Guests = Math.Max(1, Guests - 1);
    }

    [RelayCommand]
    private void CreateBooking()
    {
        Phone = SanitizePhone(Phone);

        if (SelectedRoom is null)
        {
            BookingMessage = "Сначала выберите класс номера.";
            return;
        }

        if (string.IsNullOrWhiteSpace(GuestName) || string.IsNullOrWhiteSpace(Phone))
        {
            BookingMessage = "Введите имя гостя и номер телефона цифрами, максимум 13 цифр.";
            return;
        }

        var booking = new BookingRecord
        {
            GuestName = GuestName.Trim(),
            Phone = Phone.Trim(),
            RoomClass = SelectedRoom.Name,
            CheckInDate = CheckInDate ?? Today,
            Nights = Nights,
            Guests = Guests,
            TotalPrice = CalculateTotal(),
            Status = "Новая"
        };

        booking.Id = database.AddBooking(booking);
        Bookings.Insert(0, booking);

        BookingMessage = $"Бронь создана: {SelectedRoom.Name}, сумма {TotalPriceText}.";
        GuestName = "";
        Phone = "";
        NotifyStatsChanged();
    }

    [RelayCommand]
    private void SaveBooking()
    {
        if (CurrentUser?.Role != "Персонал")
        {
            StaffMessage = "Сохранение доступно только после входа персонала.";
            return;
        }

        if (SelectedBooking is null)
        {
            StaffMessage = "Выберите бронь из списка.";
            return;
        }

        SelectedBooking.Phone = SanitizePhone(SelectedBooking.Phone);
        database.UpdateBooking(SelectedBooking);
        StaffMessage = $"Бронь #{SelectedBooking.Id} сохранена.";
        ReloadData(SelectedBooking.Id, selectedRoomId: null);
    }

    [RelayCommand]
    private void SaveRoom()
    {
        if (CurrentUser?.Role != "Админ")
        {
            AdminMessage = "Редактирование номеров доступно только администратору.";
            return;
        }

        if (SelectedEditableRoom is null)
        {
            AdminMessage = "Выберите класс номера.";
            return;
        }

        database.UpdateRoom(SelectedEditableRoom);
        AdminMessage = $"Класс «{SelectedEditableRoom.Name}» сохранен.";
        ReloadData(selectedBookingId: null, SelectedEditableRoom.Id);
    }

    private void ReloadData(int? selectedBookingId = null, int? selectedRoomId = null)
    {
        RoomClasses.Clear();
        foreach (var room in database.LoadRooms())
        {
            RoomClasses.Add(room);
        }

        Bookings.Clear();
        foreach (var booking in database.LoadBookings())
        {
            Bookings.Add(booking);
        }

        SelectedRoom = selectedRoomId is null
            ? RoomClasses.FirstOrDefault()
            : RoomClasses.FirstOrDefault(room => room.Id == selectedRoomId) ?? RoomClasses.FirstOrDefault();
        SelectedEditableRoom = selectedRoomId is null
            ? RoomClasses.FirstOrDefault()
            : RoomClasses.FirstOrDefault(room => room.Id == selectedRoomId) ?? RoomClasses.FirstOrDefault();
        SelectedBooking = selectedBookingId is null
            ? Bookings.FirstOrDefault()
            : Bookings.FirstOrDefault(booking => booking.Id == selectedBookingId) ?? Bookings.FirstOrDefault();

        NotifyStatsChanged();
    }

    private void NotifyStatsChanged()
    {
        OnPropertyChanged(nameof(BookingsCountText));
        OnPropertyChanged(nameof(RevenueText));
        OnPropertyChanged(nameof(OccupancyText));
        OnPropertyChanged(nameof(AverageCheckText));
    }

    private decimal CalculateTotal()
    {
        var price = SelectedRoom?.PricePerNight ?? 0m;
        return price * Math.Max(1, Nights);
    }

    partial void OnPhoneChanged(string value)
    {
        var sanitized = SanitizePhone(value);
        if (sanitized != value)
        {
            Phone = sanitized;
        }
    }

    private static string SanitizePhone(string value)
    {
        return new string((value ?? "").Where(char.IsDigit).Take(13).ToArray());
    }

    private static DateTimeOffset Today => new(DateTime.Today);
}
