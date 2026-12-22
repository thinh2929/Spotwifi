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
            Loaded += (_, _) => TxtName.Focus();
        }

        private void BtnCreate_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtName.Text))
            {
                TxtError.Text = "Vui lòng nhập tên danh sách phát.";
                TxtError.Visibility = Visibility.Visible;
                return;
            }
            DialogResult = true;
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

        private void Title_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed) DragMove();
        }
    }
}
