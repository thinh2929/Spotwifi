using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Spotwifi.Models;
using Spotwifi.Views.UserControls;

namespace Spotwifi.Views.Pages
{
    /// <summary>Trang tìm kiếm: lưới "Duyệt tìm tất cả" hoặc kết quả tìm kiếm theo từ khóa.</summary>
    public partial class UcSearch : UserControl
    {
        public class Category
        {
            public string Name { get; set; } = "";
            public Brush Color { get; set; } = Brushes.Gray;
        }

        public event Action<string>? CategoryChosen;

        public UcSongList SongList => Results;
        public ObservableCollection<Song> CurrentResults { get; } = new ObservableCollection<Song>();

        public UcSearch()
        {
            InitializeComponent();
            Results.ItemsSource = CurrentResults;

            Categories.ItemsSource = new List<Category>
            {
                Make("Nhạc", "#DC148C"),        Make("Podcast", "#006450"),
                Make("Bảng xếp hạng", "#7D2A78"), Make("Mới phát hành", "#E13300"),
                Make("Nhạc Việt", "#8D67AB"),   Make("Pop", "#1E3264"),
                Make("Hip-Hop", "#BA5D07"),     Make("Indie", "#477D95"),
                Make("Thư giãn", "#148A08"),    Make("Tập trung", "#503750"),
                Make("Jazz", "#A56752"),        Make("Tâm trạng", "#E8115B"),
            };
        }

        private static Category Make(string name, string hex) =>
            new Category { Name = name, Color = (Brush)new BrushConverter().ConvertFromString(hex)! };

        public void ShowBrowse()
        {
            PanelBrowse.Visibility = Visibility.Visible;
            PanelResults.Visibility = Visibility.Collapsed;
        }

        public void ShowResults(string query, IEnumerable<Song> songs)
        {
            PanelBrowse.Visibility = Visibility.Collapsed;
            PanelResults.Visibility = Visibility.Visible;
            TxtResultTitle.Text = $"Kết quả cho “{query}”";

            CurrentResults.Clear();
            foreach (var s in songs) CurrentResults.Add(s);

            bool none = CurrentResults.Count == 0;
            TxtNoResult.Visibility = none ? Visibility.Visible : Visibility.Collapsed;
            TxtNoResult.Text = $"Không tìm thấy bài hát nào khớp với “{query}”. " +
                               "Hãy thử tìm theo tên bài hát, nghệ sĩ hoặc album.";
        }

        private void Category_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.Tag is string name)
                CategoryChosen?.Invoke(name);
        }
    }
}
