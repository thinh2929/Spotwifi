using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Spotwifi.Models;

namespace Spotwifi.Views.Pages
{
    /// <summary>Trang chủ: lưới nhanh + các mục gợi ý từ thư viện.</summary>
    public partial class UcHome : UserControl
    {
        public event Action<MediaItem>? ItemOpened;
        public event Action? ShowAllRequested;
        public event Action? ImportRequested;

        public UcHome()
        {
            InitializeComponent();
        }

        /// <param name="quick">Các ô nhỏ phía trên (tối đa 8)</param>
        /// <param name="section1">Danh sách phát của người dùng (tối đa 5)</param>
        /// <param name="section2">Album / nghệ sĩ gợi ý (tối đa 5)</param>
        public void Load(IReadOnlyList<MediaItem> quick, IReadOnlyList<MediaItem> section1,
                         IReadOnlyList<MediaItem> section2, bool hasSongs)
        {
            PanelEmpty.Visibility = hasSongs ? Visibility.Collapsed : Visibility.Visible;
            PanelContent.Visibility = hasSongs ? Visibility.Visible : Visibility.Collapsed;

            TxtSection1.Text = $"Dành riêng cho {UserProfile.Current.FirstName}";
            QuickItems.ItemsSource = quick.Take(8).ToList();
            Section1Items.ItemsSource = section1.Take(5).ToList();
            Section2Items.ItemsSource = section2.Take(5).ToList();
            Section2Header.Visibility = section2.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void Card_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.Tag is MediaItem item)
                ItemOpened?.Invoke(item);
        }

        private void BtnShowAll_Click(object sender, RoutedEventArgs e) => ShowAllRequested?.Invoke();
        private void BtnImport_Click(object sender, RoutedEventArgs e) => ImportRequested?.Invoke();

        // Chip: chỉ cho phép chọn một
        private void Chip_Click(object sender, RoutedEventArgs e)
        {
            foreach (var chip in new[] { ChipAll, ChipMusic, ChipPodcast })
                chip.IsChecked = ReferenceEquals(chip, sender);
        }
    }
}
