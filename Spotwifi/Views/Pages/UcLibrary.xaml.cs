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
        }

        private void ApplyFilter()
        { 
        }

        private void Chip_Click(object sender, RoutedEventArgs e)
        {
            // Chỉ một chip được chọn; bấm lại chip đang chọn thì quay về "Tất cả"
        }

        private void Item_Click(object sender, RoutedEventArgs e)
        {
        }

        private void RecentList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
        }

        private void List_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
        }
    }
}
