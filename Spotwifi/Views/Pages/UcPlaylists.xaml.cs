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
        }

        private void BtnPlayAll_Click(object sender, RoutedEventArgs e)
        {
            if (Current != null) PlayAllRequested?.Invoke(Current);
        }

        private void BtnMore_Click(object sender, RoutedEventArgs e)
        {
        }
    }
}
