using System.Windows;
using System.Windows.Controls;
using Spotwifi.Models;

namespace Spotwifi.Views
{
    /// <summary>
    /// Màn hình đăng nhập (giao diện). Hiện chưa có bảng người dùng trong CSDL
    /// nên chỉ kiểm tra không để trống; sau này nối với SQL Server thì sửa ở BtnLogin_Click.
    /// </summary>
    public partial class LoginWindow : Window
    {
        private bool passwordVisible = false;

        public LoginWindow()
        {
            InitializeComponent();
            Loaded += (_, _) => TxtUser.Focus();
        }

        private void TxtUser_TextChanged(object sender, TextChangedEventArgs e)
            => HintUser.Visibility = string.IsNullOrEmpty(TxtUser.Text) ? Visibility.Visible : Visibility.Collapsed;

        private void PwdBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            HintPwd.Visibility = string.IsNullOrEmpty(PwdBox.Password) ? Visibility.Visible : Visibility.Collapsed;
        }

        private void PwdText_TextChanged(object sender, TextChangedEventArgs e)
        {
            HintPwd.Visibility = string.IsNullOrEmpty(PwdText.Text) ? Visibility.Visible : Visibility.Collapsed;
        }

        private string Password => passwordVisible ? PwdText.Text : PwdBox.Password;

        private void BtnEye_Click(object sender, RoutedEventArgs e)
        {
            passwordVisible = !passwordVisible;
            if (passwordVisible)
            {
                PwdText.Text = PwdBox.Password;
                PwdText.Visibility = Visibility.Visible;
                PwdBox.Visibility = Visibility.Collapsed;
                PwdText.Focus();
                PwdText.CaretIndex = PwdText.Text.Length;
                BtnEye.Content = "\uED1A"; // biểu tượng "ẩn"
            }
            else
            {
                PwdBox.Password = PwdText.Text;
                PwdBox.Visibility = Visibility.Visible;
                PwdText.Visibility = Visibility.Collapsed;
                PwdBox.Focus();
                BtnEye.Content = "\uE7B3";
            }
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            string user = TxtUser.Text.Trim();

            if (user.Length == 0 || Password.Length == 0)
            {
                TxtError.Text = "Vui lòng nhập email/tên người dùng và mật khẩu.";
                TxtError.Visibility = Visibility.Visible;
                return;
            }

            // Tên hiển thị lấy từ phần trước dấu @ (nếu nhập email)
            int at = user.IndexOf('@');
            UserProfile.Current.DisplayName = at > 0 ? user.Substring(0, at) : user;
            if (at > 0) UserProfile.Current.Email = user;
            else UserProfile.Current.Email = user + "@example.com";

            var main = new MainWindow();
            Application.Current.MainWindow = main;
            main.Show();
            Close();
        }

        private void BtnSocial_Click(object sender, RoutedEventArgs e) => Soon();
        private void BtnForgot_Click(object sender, RoutedEventArgs e) => Soon();
        private void BtnRegister_Click(object sender, RoutedEventArgs e) => Soon();

        private void Soon() => MessageBox.Show("Tính năng này sẽ được bổ sung trong phiên bản sau.",
            "Spotwifi", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
