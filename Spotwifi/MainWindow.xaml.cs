using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using Spotwifi.Models;
using Spotwifi.Database;
using System.Collections.Generic;

namespace Spotwifi
{
    public partial class MainWindow : Window
    {
        private ObservableCollection<Song> songsList = new ObservableCollection<Song>();
        private List<Song> allSongMaster = new List<Song>();

        private MediaPlayer mediaPlayer = new MediaPlayer();
        private DispatcherTimer progressTimer = new DispatcherTimer();
        private DateTime ignoreTimerUntil = DateTime.MinValue;

        private Song? currentSong = null;
        private bool isPlaying = false;
        private bool isUserDraggingSlider = false;
        private bool isSidebarOpen = true;

        private bool isShuffle = false;
        private List<Song> shuffledSongs = new List<Song>();
        private Random rng = new Random();

        private RepeatMode repeatMode = RepeatMode.None;
        private enum RepeatMode
            {
                None, // Tắt lặp lại (No Repeat)
                //All,  // Lặp lại toàn bộ danh sách (Repeat All)
                One   // Lặp lại 1 bài duy nhất (Repeat One)
            }

        private bool isMuted = false;
        private double previousVolume = 0.7;

        private bool isShuffle = false;
        private List<Song> shuffledSongs = new List<Song>();
        private Random rng = new Random();
        public MainWindow()
        {
            InitializeComponent();

            DgSongs.ItemsSource = songsList;

            progressTimer.Interval = TimeSpan.FromMilliseconds(500);
            progressTimer.Tick += ProgressTimer_Tick;

            mediaPlayer.MediaOpened += (s, e) =>
                {
                    if (mediaPlayer.NaturalDuration.HasTimeSpan)
                    {
                        SliderProgress.Maximum = mediaPlayer.NaturalDuration.TimeSpan.TotalSeconds;
                        TxtTotalTime.Text = mediaPlayer.NaturalDuration.TimeSpan.ToString(@"mm\:ss");
                    }
                };

            mediaPlayer.MediaEnded += MediaPlayer_MediaEnded;
        }

        private string TaoMaBaiHatMoi()
        {
            if (allSongMaster.Count == 0)
                return "0001";

            int maxNumber = allSongMaster
                .Select(s => int.TryParse(s.Id, out int n) ? n : 0)
                .DefaultIfEmpty(0)
                .Max();

            return (maxNumber + 1).ToString("D4");
        }

        #region Sidebar

        private void BtnToggleSidebar_Click(object sender, RoutedEventArgs e)
        {
            isSidebarOpen = !isSidebarOpen;
            SidebarColumn.Width = isSidebarOpen
                ? new GridLength(280)
                : new GridLength(0);
            BtnToggleSidebar.Content = isSidebarOpen ? "◀" : "▶";
        }

        private void BtnTabInfo_Click(object sender, RoutedEventArgs e)
        {
            PanelSongInfo.Visibility = Visibility.Visible;
            PanelQueue.Visibility = Visibility.Collapsed;

            BtnTabInfo.Foreground = Brushes.Black;
            BtnTabInfo.BorderThickness = new Thickness(0, 0, 0, 2);
            BtnTabInfo.BorderBrush = Brushes.Black;

            BtnTabQueue.Foreground = new SolidColorBrush(Color.FromRgb(0x6C, 0x75, 0x7D));
            BtnTabQueue.BorderThickness = new Thickness(0);
        }

        private void BtnTabQueue_Click(object sender, RoutedEventArgs e)
        {
            PanelSongInfo.Visibility = Visibility.Collapsed;
            PanelQueue.Visibility = Visibility.Visible;

            BtnTabQueue.Foreground = Brushes.Black;
            BtnTabQueue.BorderThickness = new Thickness(0, 0, 0, 2);
            BtnTabQueue.BorderBrush = Brushes.Black;

            BtnTabInfo.Foreground = new SolidColorBrush(Color.FromRgb(0x6C, 0x75, 0x7D));
            BtnTabInfo.BorderThickness = new Thickness(0);
        }

        private void LbQueue_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (LbQueue.SelectedItem is Song song)
                PlaySong(song);
        }

        private void UpdateSidebar(Song song)
        {
            // Cập nhật tab "Đang phát"
            TxtSidebarTitle.Text = song.Title;
            TxtSidebarArtist.Text = song.Artist;
            TxtSidebarAlbum.Text = song.Album;
            TxtSidebarDuration.Text = song.DurationDisplay;
            TxtSidebarDateAdded.Text = song.DateAdded.ToString("dd/MM/yyyy");

            //Thiện sửa để hiển thị ảnh bìa đĩa than mặc định
            // Lấy ảnh bìa, nếu không có thì dùng ảnh đĩa than mặc định
            BitmapImage coverSource = song.CoverImage
                ?? (BitmapImage)FindResource("DefaultVinylCover");

            ImgSidebarCover.Source = coverSource;

            // --- THÊM 3 DÒNG NÀY: Cập nhật khối bài đang phát trên đầu của tab Queue ---
            TxtQueueCurrentTitle.Text = song.Title;
            TxtQueueCurrentArtist.Text = song.Artist;
            ImgQueueCurrentCover.Source = coverSource; //Thiện sửa

            // Cập nhật các bài tiếp theo trong hàng đợi
            int idx = allSongMaster.IndexOf(song);
            LbQueue.ItemsSource = allSongMaster.Skip(idx + 1).ToList();
        }

        private void CapNhatQueueSidebar(Song song)
        {
            var targetList = isShuffle && shuffledSongs.Count > 0 ? shuffledSongs : allSongMaster;
            int idx = targetList.IndexOf(song);
            LbQueue.ItemsSource = idx >= 0 ? targetList.Skip(idx + 1).ToList() : new List<Song>();
        }

        #endregion

        #region Event Handlers - Toolbar & Search

        private void BtnOpenFolder_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFolderDialog
            {
                Title = "Chọn thư mục chứa file nhạc MP3"
            };

            if (dialog.ShowDialog() == true)
            {
                string folderPath = dialog.FolderName;
                string[] files = Directory.GetFiles(folderPath, "*.mp3", SearchOption.AllDirectories);

                int countAdded = 0;

                TagLibService tagLibService = new TagLibService(); // Thiện thêm

                foreach (string file in files)
                {
                    if (allSongMaster.Any(s => s.FilePath.Equals(file, StringComparison.OrdinalIgnoreCase)))
                        continue;

                    try //Thiện sửa phần try & catch
                    {
                        // Đọc metadata từ file MP3
                        var metadata = tagLibService.ReadMetaData(file);

                        // Chuyển dữ liệu SongMetadata thành Song
                        var song = new Song
                        {
                            Id = TaoMaBaiHatMoi(),

                            Title = !string.IsNullOrWhiteSpace(metadata.Title)
                                ? metadata.Title
                                : Path.GetFileNameWithoutExtension(file),

                            Artist = !string.IsNullOrWhiteSpace(metadata.Artist)
                                ? metadata.Artist
                                : "Unknown Artist",

                            Album = !string.IsNullOrWhiteSpace(metadata.Album)
                                ? metadata.Album
                                : "Unknown Album",

                            Duration = TimeSpan.FromSeconds(metadata.DurationSeconds),

                            FilePath = metadata.FilePath,

                            CoverImagePath = metadata.CoverImagePath,

                            CoverImage = LoadCoverImage(metadata.CoverImagePath)
                        };

                        allSongMaster.Add(song);
                        songsList.Add(song);
                        countAdded++;
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Không thể đọc file:\n{file}\n\nLỗi: {ex.Message}");
                    }
                }

                if (countAdded > 0)
                    MessageBox.Show($"Đã nhập thành công {countAdded} bài hát!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            string keyword = TxtSearch.Text.Trim().ToLower();

            songsList.Clear();
            var filtered = string.IsNullOrEmpty(keyword)
                ? allSongMaster
                : allSongMaster.Where(s =>
                    (s.Title != null && s.Title.ToLower().Contains(keyword)) ||
                    (s.Artist != null && s.Artist.ToLower().Contains(keyword)) ||
                    (s.Album != null && s.Album.ToLower().Contains(keyword)));

            foreach (var song in filtered)
                songsList.Add(song);
        }

        #endregion

        #region Event Handlers - DataGrid

        private void DgSongs_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (DgSongs.SelectedItem is Song selectedSong)
                PlaySong(selectedSong);
        }

        #endregion

        #region Event Handlers - Player Controls

        private void PlaySong(Song song)
        {
            currentSong = song;

            if (File.Exists(song.FilePath))
            {
                mediaPlayer.Open(new Uri(song.FilePath));
                mediaPlayer.Play();
                isPlaying = true;
                BtnPlayPause.Content = "⏸";

                // Cập nhật Player bar
                TxtCurrentTitle.Text = song.Title;
                TxtCurrentArtist.Text = song.Artist;
                TxtTotalTime.Text = song.DurationDisplay;

                SliderProgress.Minimum = 0;
                SliderProgress.Maximum = song.Duration.TotalSeconds;
                SliderProgress.Value = 0;

                progressTimer.Start();

                // Cập nhật Sidebar
                UpdateSidebar(song);
            }
            else
            {
                MessageBox.Show("Không tìm thấy file nhạc tại đường dẫn này!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnPlayPause_Click(object sender, RoutedEventArgs e)
        {
            if (currentSong == null)
            {
                if (songsList.Count > 0)
                    PlaySong(songsList[0]);
                return;
            }

            if (isPlaying)
            {
                mediaPlayer.Pause();
                isPlaying = false;
                BtnPlayPause.Content = "▶";
                progressTimer.Stop();
            }
            else
            {
                mediaPlayer.Play();
                isPlaying = true;
                BtnPlayPause.Content = "⏸";
                progressTimer.Start();
            }
        }

        private void BtnNext_Click(object sender, RoutedEventArgs e)
        {
            if (allSongMaster.Count == 0 || currentSong == null) return;

            // Chọn danh sách đang áp dụng: ngẫu nhiên hay danh sách gốc
            var targetList = isShuffle && shuffledSongs.Count > 0 ? shuffledSongs : allSongMaster;

            int currentIndex = targetList.IndexOf(currentSong);
            if (currentIndex == -1) currentIndex = 0;

            int nextIndex = (currentIndex + 1) % targetList.Count;
            PlaySong(targetList[nextIndex]);
        }

        private void BtnPrev_Click(object sender, RoutedEventArgs e)
        {
            if (allSongMaster.Count == 0 || currentSong == null) return;

            var targetList = isShuffle && shuffledSongs.Count > 0 ? shuffledSongs : allSongMaster;

            int currentIndex = targetList.IndexOf(currentSong);
            if (currentIndex == -1) currentIndex = 0;

            int prevIndex = (currentIndex - 1 + targetList.Count) % targetList.Count;
            PlaySong(targetList[prevIndex]);
        }

        private void MediaPlayer_MediaEnded(object? sender, EventArgs e)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                if (currentSong == null || allSongMaster.Count == 0) return;

                // 1. Repeat One: phát lại chính bài hiện tại
                if (repeatMode == RepeatMode.One)
                {
                    mediaPlayer.Position = TimeSpan.Zero;
                    mediaPlayer.Play();
                    SliderProgress.Value = 0;
                    TxtCurrentTime.Text = "00:00";
                    return;
                }

                var targetList = isShuffle && shuffledSongs.Count > 0 ? shuffledSongs : allSongMaster;
                int currentIndex = targetList.IndexOf(currentSong);

                // 2. No Repeat: nếu đang ở bài cuối thì dừng hẳn
                if (repeatMode == RepeatMode.None && currentIndex >= targetList.Count - 1)
                {
                    mediaPlayer.Stop();
                    isPlaying = false;
                    BtnPlayPause.Content = "▶";
                    progressTimer.Stop();
                    SliderProgress.Value = 0;
                    TxtCurrentTime.Text = "00:00";
                    return;
                }

                // 3. Còn bài tiếp theo hoặc đang Repeat All -> chuyển bài kế tiếp
                BtnNext_Click(this, new RoutedEventArgs());
            });

        }

        private void ProgressTimer_Tick(object? sender, EventArgs e)
        {
            if (!isUserDraggingSlider && DateTime.UtcNow >= ignoreTimerUntil && mediaPlayer.NaturalDuration.HasTimeSpan)
            {
                SliderProgress.Value = mediaPlayer.Position.TotalSeconds;
                TxtCurrentTime.Text = mediaPlayer.Position.ToString(@"mm\:ss");
            }
        }

        private void Slider_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            isUserDraggingSlider = true;
            progressTimer.Stop();
        }

        private void Slider_PreviewMouseUp(object sender, MouseButtonEventArgs e)
        {
            SeekToCurrentSlider();
        }

        private void Slider_LostMouseCapture(object sender, MouseEventArgs e)
        {
            SeekToCurrentSlider();
        }

        private void SliderProgress_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (isUserDraggingSlider)
            {
                TxtCurrentTime.Text = TimeSpan.FromSeconds(SliderProgress.Value).ToString(@"mm\:ss");
            }
        }

        private void SeekToCurrentSlider()
        {
            if (!isUserDraggingSlider) return;

            isUserDraggingSlider = false;
            SeekToSeconds(SliderProgress.Value);

            if (isPlaying)
                progressTimer.Start();
        }

        private void SeekToSeconds(double seconds)
        {
            double clamped = Math.Clamp(seconds, 0, SliderProgress.Maximum);
            TimeSpan targetPos = TimeSpan.FromSeconds(clamped);

            if (isPlaying)
            {
                mediaPlayer.Pause();
                mediaPlayer.Position = targetPos;
                mediaPlayer.Play();
            }
            else
            {
                mediaPlayer.Position = targetPos;
            }

            SliderProgress.Value = clamped;
            TxtCurrentTime.Text = targetPos.ToString(@"mm\:ss");

            // Chờ ~800ms cho MediaPlayer seek xong
            ignoreTimerUntil = DateTime.UtcNow.AddMilliseconds(800);
        }

        private void BtnMute_Click(object sender, RoutedEventArgs e)
        {
            if (!isMuted)
            {
                // Lưu mức âm lượng hiện tại trước khi tắt tiếng
                if (SliderVolume.Value > 0)
                    previousVolume = SliderVolume.Value;

                SliderVolume.Value = 0;
            }
            else
            {
                // Phục hồi mức âm lượng trước khi mute (fallback 0.7 nếu trước đó là 0)
                SliderVolume.Value = previousVolume > 0 ? previousVolume : 0.7;
            }
        }

        private void SliderVolume_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (mediaPlayer == null) return;
            mediaPlayer.Volume = SliderVolume.Value;
            // Kiểm tra null vì sự kiện có thể bắn lúc InitializeComponent() chưa tạo xong BtnMute
            if (BtnMute == null) return;
            if (SliderVolume.Value <= 0)
            {
                isMuted = true;
                BtnMute.Content = "🔇";
                BtnMute.ToolTip = "Bật tiếng";
            }
            else
            {
                isMuted = false;
                previousVolume = SliderVolume.Value;
                BtnMute.Content = "🔊";
                BtnMute.ToolTip = "Tắt tiếng";
            }
        }

        #endregion

        #region Shuffle Logic

        /// <summary>
        /// Trộn danh sách bài hát theo thuật toán Fisher-Yates (không trùng lặp)
        /// </summary>
        private void TaoDanhSachShuffle()
        {
            if (allSongMaster.Count == 0) return;

            shuffledSongs = new List<Song>(allSongMaster);

            // Nếu đang có bài hát phát, tách riêng bài đó ra đưa lên đầu danh sách
            if (currentSong != null)
            {
                shuffledSongs.Remove(currentSong);
            }

            // Thuật toán Fisher-Yates trộn từ cuối lên đầu
            int n = shuffledSongs.Count;
            while (n > 1)
            {
                n--;
                int k = rng.Next(n + 1);
                // Hoán vị 2 phần tử
                Song temp = shuffledSongs[k];
                shuffledSongs[k] = shuffledSongs[n];
                shuffledSongs[n] = temp;
            }

            // Đưa bài đang phát vào lại vị trí đầu tiên
            if (currentSong != null)
            {
                shuffledSongs.Insert(0, currentSong);
            }
        }

        private void BtnShuffle_Click(object sender, RoutedEventArgs e)
        {
            isShuffle = !isShuffle;

            if (isShuffle)
            {
                TaoDanhSachShuffle();
                // Đổi màu nút để báo hiệu đang BẬT (màu đen hoặc xanh)
                BtnShuffle.Foreground = Brushes.Black;
                BtnShuffle.FontWeight = FontWeights.Bold;
            }
            else
            {
                shuffledSongs.Clear();
                // Trả màu nút về mặc định (xám)
                BtnShuffle.Foreground = new SolidColorBrush(Color.FromRgb(0x6C, 0x75, 0x7D));
                BtnShuffle.FontWeight = FontWeights.Normal;
            }

            // Cập nhật lại tab Danh sách chờ (Queue) ở Sidebar phải
            if (currentSong != null)
            {
                CapNhatQueueSidebar(currentSong);
            }
        }

        #endregion

        #region Repeat Logic

        private void BtnRepeat_Click(object sender, RoutedEventArgs e)
        {
            // Xoay vòng: Tắt -> Lặp tất cả -> Lặp 1 bài -> Tắt
            repeatMode = repeatMode switch
            {
                RepeatMode.None => RepeatMode.One,
                _               => RepeatMode.None
            };

            switch (repeatMode)
            {
                case RepeatMode.None:
                    BtnRepeat.Content = "🔁";
                    BtnRepeat.Foreground = new SolidColorBrush(Color.FromRgb(0x6C, 0x75, 0x7D));
                    BtnRepeat.FontWeight = FontWeights.Normal;
                    BtnRepeat.ToolTip = "Chế độ lặp: Tắt";
                    break;

                case RepeatMode.One:
                    BtnRepeat.Content = "🔂";
                    BtnRepeat.Foreground = new SolidColorBrush(Color.FromRgb(0x1D, 0xB9, 0x54));
                    BtnRepeat.FontWeight = FontWeights.Bold;
                    BtnRepeat.ToolTip = "Chế độ lặp: 1 bài";
                    break;
            }
        }

        #endregion

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            // Không chặn phím khi người dùng đang nhập trong ô tìm kiếm
            if (TxtSearch.IsKeyboardFocusWithin || Keyboard.FocusedElement is TextBox)
                return;

            switch (e.Key)
            {
                case Key.Space:
                    BtnPlayPause_Click(this, new RoutedEventArgs());
                    e.Handled = true; // Tránh kích hoạt lại nút đang giữ focus (VD: BtnPlayPause)
                    break;

                case Key.Left:
                case Key.Right:
                    if (currentSong == null) return;

                    double delta = (e.Key == Key.Right) ? 5.0 : -5.0;
                    // Nếu bấm liên tiếp trong lúc cooldown, lấy vị trí từ SliderProgress.Value để cộng dồn mượt
                    double currentSec = DateTime.UtcNow < ignoreTimerUntil
                        ? SliderProgress.Value
                        : mediaPlayer.Position.TotalSeconds;

                    SeekToSeconds(currentSec + delta);
                    e.Handled = true;
                    break;

                case Key.Up:
                case Key.Down:
                    double volStep = (e.Key == Key.Up) ? 0.05 : -0.05;
                    SliderVolume.Value = Math.Clamp(SliderVolume.Value + volStep, 0.0, 1.0);
                    e.Handled = true;
                    break;
            }
        }

        //Thiện thêm phương thức chuyển đổi string sang BitmapImage
        private BitmapImage? LoadCoverImage(string? imagePath)
        {
            if (string.IsNullOrWhiteSpace(imagePath) ||
                !File.Exists(imagePath))
            {
                return null;
            }

            try
            {
                BitmapImage bitmap = new BitmapImage();

                bitmap.BeginInit();

                bitmap.CacheOption = BitmapCacheOption.OnLoad;

                bitmap.UriSource = new Uri(imagePath, UriKind.Absolute);

                bitmap.EndInit();

                bitmap.Freeze();

                return bitmap;
            }
            catch
            {
                return null;
            }
        }
    }
}
