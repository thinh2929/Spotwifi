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

        public void Load(IReadOnlyList<MediaItem> quick, IReadOnlyList<MediaItem> section1,
                         IReadOnlyList<MediaItem> section2, bool hasSongs)
        {
        }

        private void Card_Click(object sender, RoutedEventArgs e)
        {
        }

        private void BtnShowAll_Click(object sender, RoutedEventArgs e) => ShowAllRequested?.Invoke();
        private void BtnImport_Click(object sender, RoutedEventArgs e) => ImportRequested?.Invoke();

        // Chip: chỉ cho phép chọn một
        private void Chip_Click(object sender, RoutedEventArgs e)
        {
        }
    }
}
