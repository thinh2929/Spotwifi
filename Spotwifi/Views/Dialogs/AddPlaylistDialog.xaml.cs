using System.Windows;
using System.Windows.Input;

namespace Spotwifi.Views.Dialogs
{
    public partial class AddPlaylistDialog : Window
    {
        public string PlaylistName => TxtName.Text.Trim();
        public string PlaylistDescription => TxtDescription.Text.Trim();

        public AddPlaylistDialog()
        {
            InitializeComponent();

        }

        private void BtnCreate_Click(object sender, RoutedEventArgs e)
        {
            if (PlaylistName.Length == 0)
            {
                TxtError.Text = "Vui lòng nhập tên danh sách phát.";
                TxtError.Visibility = Visibility.Visible;
                TxtName.Focus();
                return;
            }
            DialogResult = true;
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

        private void Title_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
        }
    }
}
