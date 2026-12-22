using System;
using System.Windows;
using System.Windows.Controls;
using Spotwifi.Models;

namespace Spotwifi.Views.Pages
{
    /// <summary>Trang "Tài khoản".</summary>
    public partial class UcAccount : UserControl
    {
        public event Action? LogoutRequested;

        public UcAccount()
        {
            InitializeComponent();
        }

        public void Refresh()
        {
            TxtInitial.Text = UserProfile.Current.Initial;
            TxtName.Text = UserProfile.Current.DisplayName;
            TxtEmail.Text = UserProfile.Current.Email;
        }

        private void Soon_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Tính năng này sẽ được bổ sung trong phiên bản sau.", "Spotwifi",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void Logout_Click(object sender, RoutedEventArgs e) => LogoutRequested?.Invoke();
    }
}
