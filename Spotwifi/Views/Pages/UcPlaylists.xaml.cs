using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Spotwifi.Models;
using Spotwifi.Views.UserControls;

namespace Spotwifi.Views.Pages
{
    /// <summary>Chi tiết Playlist / Album / Nghệ sĩ / Bài hát đã thích.</summary>
    public partial class UcPlaylists : UserControl
    {
        public event Action<Playlist>? PlayAllRequested;
        public event Action<Playlist>? DeleteRequested;

        public Playlist? Current { get; private set; }
        public UcSongList Songs => SongList;

        public UcPlaylists()
        {
            InitializeComponent();
        }

        public void Show(Playlist playlist)
        {
            Current = playlist;

            // Ảnh bìa (dùng chung template với MediaItem)
            CoverHost.Content = new MediaItem
            {
                Title = playlist.Name,
                Cover = playlist.Cover,
                Kind = playlist.Kind,
                Source = playlist
            };

            TxtKind.Text = playlist.KindLabel;
            TxtName.Text = playlist.Name;
            TxtName.FontSize = playlist.Name.Length > 22 ? 36 : 56;
            TxtDesc.Text = playlist.Description;
            TxtDesc.Visibility = string.IsNullOrWhiteSpace(playlist.Description) ? Visibility.Collapsed : Visibility.Visible;

            string owner = string.IsNullOrWhiteSpace(playlist.Owner) ? UserProfile.Current.DisplayName : playlist.Owner;
            TxtOwner.Text = owner;
            TxtOwnerInitial.Text = owner.Substring(0, 1).ToUpper();
            TxtStats.Text = playlist.StatsText;

            SongList.RemoveText = playlist.Kind switch
            {
                MediaKind.Playlist => "Xóa khỏi danh sách phát",
                MediaKind.Liked => "Bỏ khỏi bài hát đã thích",
                _ => "Xóa khỏi thư viện"
            };

            // Chỉ playlist do người dùng tạo mới có nút "..." (xóa playlist)
            BtnMore.Visibility = playlist.Kind == MediaKind.Playlist ? Visibility.Visible : Visibility.Collapsed;

            SongList.ItemsSource = playlist.Songs;
        }

        private void BtnPlayAll_Click(object sender, RoutedEventArgs e)
        {
            if (Current != null) PlayAllRequested?.Invoke(Current);
        }

        private void BtnMore_Click(object sender, RoutedEventArgs e)
        {
            if (Current == null) return;

            var menu = new ContextMenu
            {
                Style = (Style)FindResource("DarkContextMenu"),
                PlacementTarget = BtnMore,
                Placement = PlacementMode.Bottom
            };
            var del = new MenuItem { Header = "Xóa danh sách phát" };
            del.Click += (_, _) => DeleteRequested?.Invoke(Current);
            menu.Items.Add(del);
            menu.IsOpen = true;
        }
    }
}
