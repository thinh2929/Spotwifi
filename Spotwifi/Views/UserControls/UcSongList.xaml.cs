using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Spotwifi.Models;

namespace Spotwifi.Views.UserControls
{
    /// <summary>Bảng danh sách bài hát phong cách Spotify (dùng ở Playlist, Album, Tìm kiếm).</summary>
    public partial class UcSongList : UserControl
    {
        public event Action<Song>? SongActivated;          // double-click / "Phát bài"
        public event Action<Song>? AddToPlaylistRequested; // "Thêm vào danh sách phát"
        public event Action<Song>? FavoriteToggled;        // "Yêu thích"
        public event Action<Song>? RemoveRequested;        // "Xóa ..."
        public event Action? ImportFolderRequested;        // nút "Chọn thư mục nhạc"
        public event Action? ImportFilesRequested;         // nút "Chọn file MP3"

        /// <summary>Hiện hai nút chọn file / thư mục MP3 ở đầu bảng.</summary>
        public bool ShowImportBar
        {
            get => ImportBar.Visibility == Visibility.Visible;
            set => ImportBar.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>Nội dung mục xóa trong menu chuột phải (đổi theo ngữ cảnh).</summary>
        public string RemoveText { get; set; } = "Xóa khỏi thư viện";

        /// <summary>Danh sách bài hát hiển thị trong bảng.</summary>
        public IEnumerable? ItemsSource
        {
            get => List.ItemsSource;
            set => List.ItemsSource = value;
        }

        public UcSongList()
        {
            InitializeComponent();
        }


        private void BtnImportFolder_Click(object sender, RoutedEventArgs e) => ImportFolderRequested?.Invoke();
        private void BtnImportFiles_Click(object sender, RoutedEventArgs e) => ImportFilesRequested?.Invoke();


        private void List_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
        }

        // Chuột phải: chọn dòng trước khi mở menu
        private void List_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
        }

        // Cuộn chuột trên danh sách -> chuyển cho ScrollViewer của trang
        private void List_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
        }

        private void List_ContextMenuOpening(object sender, ContextMenuEventArgs e)
        {
        }

    }
}