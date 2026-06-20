using System.Linq;
using Avalonia.Controls;

namespace HotelBookingAvalonia.Views;

public partial class MainWindow : Window
{
    private bool isFormattingPhone;

    public MainWindow()
    {
        InitializeComponent();
    }

    private void PhoneTextBox_OnTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (isFormattingPhone || sender is not TextBox textBox)
        {
            return;
        }

        var currentText = textBox.Text ?? "";
        var digitsOnly = new string(currentText.Where(char.IsDigit).Take(13).ToArray());
        if (digitsOnly == currentText)
        {
            return;
        }

        isFormattingPhone = true;
        textBox.Text = digitsOnly;
        textBox.CaretIndex = digitsOnly.Length;
        isFormattingPhone = false;
    }
}
