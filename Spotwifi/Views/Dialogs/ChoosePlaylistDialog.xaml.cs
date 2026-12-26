using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using Spotwifi.Models;

namespace Spotwifi.Views.Dialogs
{
    /// <summary>Hộp thoại chọn danh sách phát để thêm bài hát vào.</summary>
    public partial class ChoosePlaylistDialog : Window
    {
        public Playlist? Selected { get; private set; }
        public bool CreateNew { get; private set; }

        public ChoosePlaylistDialog(IEnumerable<Playlist> playlists)
        {
            InitializeComponent();
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
        }

        private void LbPlaylists_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
        }

        private void BtnNew_Click(object sender, RoutedEventArgs e)
        {
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

        private void Title_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed) DragMove();
        }
    }
}
