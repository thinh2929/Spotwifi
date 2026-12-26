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
        }

        private void Soon_Click(object sender, RoutedEventArgs e)
        {
        }

        private void Logout_Click(object sender, RoutedEventArgs e) => LogoutRequested?.Invoke();
    }
}
