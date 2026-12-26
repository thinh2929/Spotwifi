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
           
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
           
        }

        private void BtnSocial_Click(object sender, RoutedEventArgs e) => Soon();
        private void BtnForgot_Click(object sender, RoutedEventArgs e) => Soon();
        private void BtnRegister_Click(object sender, RoutedEventArgs e) => Soon();

        private void Soon() => MessageBox.Show("Tính năng này sẽ được bổ sung trong phiên bản sau.",
            "Spotwifi", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
