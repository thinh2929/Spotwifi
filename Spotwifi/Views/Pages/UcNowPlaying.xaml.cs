using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Spotwifi.Models;

namespace Spotwifi.Views.Pages
{
    /// <summary>Màn hình "Đang phát" + hàng đợi (thay cho sidebar phải cũ).</summary>
    public partial class UcNowPlaying : UserControl
    {
        public event Action<Song>? QueueSongActivated;
        public event Action<Song>? LikeClicked;

        private Song? current;

        public UcNowPlaying()
        {
            InitializeComponent();
        }

        public void Update(Song? song, IEnumerable<Song> upcoming, string contextName)
        {
            current = song;
            LbQueue.ItemsSource = upcoming;

            if (song == null)
            {
                TxtTitle.Text = "Chưa chọn bài hát";
                TxtArtist.Text = "—";
                TxtInfo.Text = "";
                TxtContext.Text = "Thư viện";
                TxtQueueTitle.Text = "";
                TxtQueueArtist.Text = "";
                TxtQueueDuration.Text = "";
                BtnLike.Visibility = Visibility.Collapsed;
                return;
            }

            ImageSource cover = song.CoverImage ?? (ImageSource)FindResource("DefaultVinylCover");

            TxtFrom.Text = "Đang phát từ " + contextName.ToLower();
            TxtContext.Text = contextName;
            TxtTitle.Text = song.Title;
            TxtArtist.Text = song.Artist;
            TxtInfo.Text = $"Album: {song.Album}  •  Thời lượng: {song.DurationDisplay}  •  Thêm ngày {song.DateAdded:dd/MM/yyyy}";
            CoverBrush.ImageSource = cover;

            QueueCurrentBrush.ImageSource = cover;
            TxtQueueTitle.Text = song.Title;
            TxtQueueArtist.Text = song.Artist;
            TxtQueueDuration.Text = song.DurationDisplay;
            TxtNextFrom.Text = "Tiếp theo từ: " + contextName;

            BtnLike.Visibility = Visibility.Visible;
            RefreshLike();
        }

        public void RefreshLike()
        {
            if (current == null) return;
            BtnLike.Content = current.IsFavorite ? "\uEB52" : "\uEB51";
            BtnLike.Foreground = current.IsFavorite
                ? (Brush)new BrushConverter().ConvertFromString("#1ED760")!
                : (Brush)new BrushConverter().ConvertFromString("#B3B3B3")!;
        }

        private void BtnLike_Click(object sender, RoutedEventArgs e)
        {
            if (current != null) LikeClicked?.Invoke(current);
        }

        private void LbQueue_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (LbQueue.SelectedItem is Song s) QueueSongActivated?.Invoke(s);
        }
    }
}
