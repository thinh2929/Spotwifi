using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Spotwifi.Models;

namespace Spotwifi.Views.Pages
{
    /// <summary>Trang "Thư viện của bạn".</summary>
    public partial class UcLibrary : UserControl
    {
        public event Action<MediaItem>? ItemOpened;

        private List<MediaItem> allItems = new List<MediaItem>();

        public UcLibrary()
        {
            InitializeComponent();
        }

        public void Load(IEnumerable<MediaItem> items)
        {
            allItems = items.ToList();
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            IEnumerable<MediaItem> q = allItems;
            if (ChipPlaylist.IsChecked == true) q = q.Where(i => i.Kind == MediaKind.Playlist || i.Kind == MediaKind.Liked);
            else if (ChipAlbum.IsChecked == true) q = q.Where(i => i.Kind == MediaKind.Album);
            else if (ChipArtist.IsChecked == true) q = q.Where(i => i.Kind == MediaKind.Artist);

            var list = q.ToList();
            TopItems.ItemsSource = list.Take(3).ToList();
            RecentList.ItemsSource = list;
            TxtEmpty.Visibility = list.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void Chip_Click(object sender, RoutedEventArgs e)
        {
            // Chỉ một chip được chọn; bấm lại chip đang chọn thì quay về "Tất cả"
            var chips = new[] { ChipAll, ChipPlaylist, ChipAlbum, ChipArtist };
            bool wasChecked = ((System.Windows.Controls.Primitives.ToggleButton)sender).IsChecked == true;
            foreach (var chip in chips) chip.IsChecked = false;
            ((System.Windows.Controls.Primitives.ToggleButton)(wasChecked ? sender : ChipAll)).IsChecked = true;
            ApplyFilter();
        }

        private void Item_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.Tag is MediaItem item)
                ItemOpened?.Invoke(item);
        }

        private void RecentList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (RecentList.SelectedItem is MediaItem item)
                ItemOpened?.Invoke(item);
        }

        private void List_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (e.Handled) return;
            e.Handled = true;
            var args = new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta)
            {
                RoutedEvent = UIElement.MouseWheelEvent,
                Source = sender
            };
            if (((FrameworkElement)sender).Parent is UIElement parent)
                parent.RaiseEvent(args);
        }
    }
}
