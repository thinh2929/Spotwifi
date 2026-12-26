using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Spotwifi.Models;

namespace Spotwifi.Views.Pages
{
    /// <summary>Màn hình "Đang phát" + hàng đợi (thay cho sidebar phải cũ).</summary>
    public partial class UcNowPlaying : UserControl
    {
        public event Action<Song>? QueueSongActivated;

        private Song? current;

        public UcNowPlaying()
        {
            InitializeComponent();
        }

        public void Update(Song? song, IEnumerable<Song> upcoming, string contextName)
        {
        }

        private void LbQueue_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
        }
    }
}
