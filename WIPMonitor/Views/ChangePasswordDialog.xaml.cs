using System.Windows;

namespace WIPMonitor.Views;

public partial class ChangePasswordDialog : Window
{
    public string NewPassword { get; private set; } = "";

    public ChangePasswordDialog(string userId)
    {
        InitializeComponent();
        HeaderText.Text = $"Đổi mật khẩu cho: {userId}";
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var p1 = Pwd1.Password;
        var p2 = Pwd2.Password;

        if (string.IsNullOrWhiteSpace(p1))
        {
            ShowError("Mật khẩu không được để trống.");
            return;
        }
        if (p1 != p2)
        {
            ShowError("Hai mật khẩu không khớp.");
            return;
        }

        NewPassword = p1;
        DialogResult = true;
        Close();
    }

    private void ShowError(string msg)
    {
        ErrorText.Text = msg;
        ErrorText.Visibility = Visibility.Visible;
    }
}
