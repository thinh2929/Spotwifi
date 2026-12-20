using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using Spotwifi.Database;
using Spotwifi.Models;
using Spotwifi.Views;
using Spotwifi.Views.Dialogs;
using Spotwifi.Views.Pages;
using Spotwifi.Views.UserControls;

namespace Spotwifi
{
    public partial class MainWindow : Window
    {
        // ====================== DỮ LIỆU ======================
        private readonly List<Song> allSongMaster = new List<Song>();
        private readonly List<Playlist> userPlaylists = new List<Playlist>();

        // Danh sách đang phát (queue) và tên ngữ cảnh ("Đêm Sài Gòn", "Thư viện"...)
        private List<Song> playbackList = new List<Song>();
        private string playbackContext = "Thư viện";

        // ====================== PHÁT NHẠC ======================
        private readonly MediaPlayer mediaPlayer = new MediaPlayer();
        private readonly DispatcherTimer progressTimer = new DispatcherTimer();
        private DateTime ignoreTimerUntil = DateTime.MinValue;

        private Song? currentSong = null;
        private bool isPlaying = false;
        private bool isUserDraggingSlider = false;

        private bool isShuffle = false;
        private List<Song> shuffledSongs = new List<Song>();
        private readonly Random rng = new Random();

        private RepeatMode repeatMode = RepeatMode.None;
        private enum RepeatMode
        {
            None, // Tắt lặp lại (No Repeat)
            One   // Lặp lại 1 bài duy nhất (Repeat One)
        }

        private bool isMuted = false;
        private double previousVolume = 0.7;

        // ====================== GIAO DIỆN ======================
        private readonly UcHome homePage = new UcHome();
        private readonly UcSearch searchPage = new UcSearch();
        private readonly UcLibrary libraryPage = new UcLibrary();
        private readonly UcPlaylists detailPage = new UcPlaylists();
        private readonly UcNowPlaying nowPlayingPage = new UcNowPlaying();
        private readonly UcAccount accountPage = new UcAccount();

        private UserControl? currentPage;
        private UserControl? pageBeforeNowPlaying;

        private static readonly Brush GreenBrush = new SolidColorBrush(Color.FromRgb(0x1E, 0xD7, 0x60));
        private static readonly Brush GrayBrush = new SolidColorBrush(Color.FromRgb(0xB3, 0xB3, 0xB3));

        public MainWindow()
        {
            InitializeComponent();

            BtnAvatar.Content = UserProfile.Current.Initial;

            progressTimer.Interval = TimeSpan.FromMilliseconds(500);
            progressTimer.Tick += ProgressTimer_Tick;

            mediaPlayer.MediaOpened += (s, e) =>
            {
                if (mediaPlayer.NaturalDuration.HasTimeSpan)
                {
                    PlayerBar.SliderProgress.Maximum = mediaPlayer.NaturalDuration.TimeSpan.TotalSeconds;
                    PlayerBar.TxtTotalTime.Text = FormatTime(mediaPlayer.NaturalDuration.TimeSpan);
                }
            };
            mediaPlayer.MediaEnded += MediaPlayer_MediaEnded;

            WireChildControls();
            WirePages();
            RefreshAll();
            Navigate(homePage);
        }


        /// <summary>Gắn sự kiện cho các control nằm trong UcSidebar và UcPlayerBottom.</summary>
        private void WireChildControls()
        {
            // --- UcPlayerBottom ---
            PlayerBar.BtnShuffle.Click += BtnShuffle_Click;
            PlayerBar.BtnPrev.Click += BtnPrev_Click;
            PlayerBar.BtnPlayPause.Click += BtnPlayPause_Click;
            PlayerBar.BtnNext.Click += BtnNext_Click;
            PlayerBar.BtnRepeat.Click += BtnRepeat_Click;
            PlayerBar.BtnLike.Click += BtnLike_Click;
            PlayerBar.BtnNowPlaying.Click += BtnNowPlaying_Click;
            PlayerBar.BtnQueue.Click += BtnNowPlaying_Click;
            PlayerBar.BtnMute.Click += BtnMute_Click;
            PlayerBar.BtnExpand.Click += BtnMax_Click;

            PlayerBar.SliderProgress.PreviewMouseDown += Slider_PreviewMouseDown;
            PlayerBar.SliderProgress.PreviewMouseUp += Slider_PreviewMouseUp;
            PlayerBar.SliderProgress.ValueChanged += SliderProgress_ValueChanged;
            PlayerBar.SliderProgress.LostMouseCapture += Slider_LostMouseCapture;
            PlayerBar.SliderVolume.ValueChanged += SliderVolume_ValueChanged;
            mediaPlayer.Volume = PlayerBar.SliderVolume.Value;

            // --- UcSidebar ---
            Sidebar.BtnLibraryTitle.Click += BtnLibraryOpen_Click;
            Sidebar.BtnLibraryExpand.Click += BtnLibraryOpen_Click;
            Sidebar.BtnAddMenu.Click += BtnAddMenu_Click;
            Sidebar.BtnLibSearch.Click += BtnLibSearch_Click;
            Sidebar.ChipPlaylist.Click += LibChip_Click;
            Sidebar.ChipAlbum.Click += LibChip_Click;
            Sidebar.ChipArtist.Click += LibChip_Click;
            Sidebar.LbLibrary.PreviewMouseLeftButtonUp += LbLibrary_PreviewMouseLeftButtonUp;

            // Nút chọn file / thư mục MP3 ở đầu trang danh sách
            detailPage.Songs.ImportFolderRequested += () => BtnImportFolder_Click(this, new RoutedEventArgs());
            detailPage.Songs.ImportFilesRequested += ImportFilesFlow;
        }

        // =====================================================================
        //  ĐIỀU HƯỚNG & KẾT NỐI CÁC TRANG
        // =====================================================================
        #region Navigation

        private void WirePages()
        {
            // Trang chủ
            homePage.ItemOpened += OpenMedia;
            homePage.ShowAllRequested += () => Navigate(libraryPage);
            homePage.ImportRequested += () => BtnImportFolder_Click(this, new RoutedEventArgs());

            // Thư viện
            libraryPage.ItemOpened += OpenMedia;

            // Tìm kiếm
            searchPage.CategoryChosen += name => TxtSearch.Text = name;
            WireSongList(searchPage.SongList, () => searchPage.CurrentResults, () => "Kết quả tìm kiếm");

            // Chi tiết playlist / album / nghệ sĩ
            WireSongList(detailPage.Songs, () => detailPage.Current?.Songs, () => detailPage.Current?.Name ?? "Thư viện");
            detailPage.PlayAllRequested += pl =>
            {
                var first = pl.Songs.FirstOrDefault();
                if (first != null) PlayFrom(first, pl.Songs, pl.Name);
            };
            detailPage.DeleteRequested += DeletePlaylist;

            // Đang phát / hàng đợi
            nowPlayingPage.QueueSongActivated += s => PlayFrom(s, playbackList, playbackContext);
            nowPlayingPage.LikeClicked += ToggleFavorite;

            // Tài khoản
            accountPage.LogoutRequested += Logout;
        }

        private void WireSongList(UcSongList list, Func<IEnumerable<Song>?> source, Func<string> contextName)
        {
            list.SongActivated += s =>
            {
                var src = source();
                PlayFrom(s, src ?? allSongMaster, contextName());
            };
            list.AddToPlaylistRequested += AddSongToPlaylistFlow;
            list.FavoriteToggled += ToggleFavorite;
            list.RemoveRequested += RemoveSong;
        }

        private void Navigate(UserControl page)
        {
            currentPage = page;
            PageHost.Content = page;
            UpdateNowPlayingButton();
        }

        private void OpenMedia(MediaItem item) => OpenPlaylist(item.Source);

        private void OpenPlaylist(Playlist playlist)
        {
            detailPage.Show(playlist);
            Navigate(detailPage);
        }

        private void BtnHome_Click(object sender, RoutedEventArgs e)
        {
            TxtSearch.Text = string.Empty;
            Navigate(homePage);
        }

        private void BtnLibraryOpen_Click(object sender, RoutedEventArgs e) => Navigate(libraryPage);

        private void BtnLibSearch_Click(object sender, RoutedEventArgs e) => TxtSearch.Focus();

        private void BtnAvatar_Click(object sender, RoutedEventArgs e)
        {
            accountPage.Refresh();
            Navigate(accountPage);
        }

        private void BtnPremium_Click(object sender, RoutedEventArgs e) => ShowSoon();
        private void BtnBell_Click(object sender, RoutedEventArgs e) => ShowSoon();

        private static void ShowSoon() =>
            MessageBox.Show("Tính năng này sẽ được bổ sung trong phiên bản sau.", "Spotwifi",
                MessageBoxButton.OK, MessageBoxImage.Information);

        private void BtnNowPlaying_Click(object sender, RoutedEventArgs e)
        {
            if (currentPage == nowPlayingPage)
            {
                Navigate(pageBeforeNowPlaying ?? homePage);
            }
            else
            {
                pageBeforeNowPlaying = currentPage;
                UpdateNowPlayingPage();
                Navigate(nowPlayingPage);
            }
        }

        private void UpdateNowPlayingButton()
        {
            // Biểu tượng màn hình sáng xanh khi đang ở trang "Đang phát"
            PlayerBar.BtnNowPlaying.Foreground = currentPage == nowPlayingPage ? GreenBrush : GrayBrush;
            PlayerBar.BtnQueue.Foreground = currentPage == nowPlayingPage ? GreenBrush : GrayBrush;
        }

        private void Logout()
        {
            var r = MessageBox.Show("Bạn có chắc muốn đăng xuất?", "Đăng xuất",
                MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (r != MessageBoxResult.Yes) return;

            mediaPlayer.Stop();
            progressTimer.Stop();

            var login = new LoginWindow();
            Application.Current.MainWindow = login;
            login.Show();
            Close();
        }

        #endregion

        // =====================================================================
        //  CỬA SỔ (HEADER FLAT)
        // =====================================================================
        #region Window chrome

        private void BtnMin_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

        private void BtnMax_Click(object sender, RoutedEventArgs e) =>
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

        private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();

        private void Window_StateChanged(object? sender, EventArgs e)
        {
            // Khi phóng to, cửa sổ không viền bị tràn ra ngoài màn hình vài pixel
            bool max = WindowState == WindowState.Maximized;
            RootGrid.Margin = max ? new Thickness(7) : new Thickness(0);
            BtnMax.Content = max ? "\uE923" : "\uE922";
            BtnMax.ToolTip = max ? "Khôi phục" : "Phóng to";
        }

        private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            progressTimer.Stop();
            mediaPlayer.Close();
        }

        #endregion

        // =====================================================================
        //  DỮ LIỆU THƯ VIỆN (xây danh sách hiển thị từ allSongMaster)
        // =====================================================================
        #region Library data

        private Playlist BuildLiked()
        {
            var p = new Playlist
            {
                Name = "Bài hát đã thích",
                Kind = MediaKind.Liked,
                Owner = UserProfile.Current.DisplayName
            };
            foreach (var s in allSongMaster.Where(x => x.IsFavorite)) p.Songs.Add(s);
            return p;
        }

        private List<Playlist> BuildGroups(MediaKind kind)
        {
            var groups = kind == MediaKind.Album
                ? allSongMaster.GroupBy(s => string.IsNullOrWhiteSpace(s.Album) ? "Unknown Album" : s.Album)
                : allSongMaster.GroupBy(s => string.IsNullOrWhiteSpace(s.Artist) ? "Unknown Artist" : s.Artist);

            return groups
                .Select(g =>
                {
                    var p = new Playlist
                    {
                        Name = g.Key,
                        Kind = kind,
                        Owner = kind == MediaKind.Album ? g.First().Artist : g.Key,
                        CreatedAt = g.Max(x => x.DateAdded)
                    };
                    foreach (var s in g) p.Songs.Add(s);
                    return p;
                })
                .OrderByDescending(p => p.CreatedAt)
                .ToList();
        }

        private static string FormatDay(DateTime d)
        {
            int days = (DateTime.Today - d.Date).Days;
            if (days <= 0) return "Hôm nay";
            if (days == 1) return "Hôm qua";
            return $"{d.Day} thg {d.Month}, {d.Year}";
        }

        private MediaItem ToItem(Playlist p)
        {
            string user = UserProfile.Current.DisplayName;
            var item = new MediaItem
            {
                Title = p.Name,
                Kind = p.Kind,
                Source = p,
                Cover = p.Cover,
                SavedText = FormatDay(p.CreatedAt)
            };

            switch (p.Kind)
            {
                case MediaKind.Liked:
                    item.TypeText = "Danh sách phát";
                    item.Creator = user;
                    item.Subtitle = $"Danh sách phát · {p.Songs.Count} bài hát";
                    item.SavedText = "Hôm nay";
                    break;
                case MediaKind.Album:
                    item.TypeText = "Album";
                    item.Creator = p.Owner;
                    item.Subtitle = $"Album · {p.Owner}";
                    break;
                case MediaKind.Artist:
                    item.TypeText = "Nghệ sĩ";
                    item.Creator = p.Name;
                    item.Subtitle = "Nghệ sĩ";
                    break;
                default:
                    item.TypeText = "Danh sách phát";
                    item.Creator = user;
                    item.Subtitle = $"Danh sách phát · {user}";
                    break;
            }
            return item;
        }

        /// <summary>Liked + playlist (mới nhất trước) + album. Có thể lọc theo loại.</summary>
        private List<MediaItem> BuildLibraryItems(MediaKind? filter)
        {
            var items = new List<MediaItem>();

            if (filter == null || filter == MediaKind.Playlist)
            {
                items.Add(ToItem(BuildLiked()));
                items.AddRange(userPlaylists.OrderByDescending(p => p.CreatedAt).Select(ToItem));
            }
            if (filter == null || filter == MediaKind.Album)
                items.AddRange(BuildGroups(MediaKind.Album).Select(ToItem));
            if (filter == MediaKind.Artist)
                items.AddRange(BuildGroups(MediaKind.Artist).Select(ToItem));

            return items;
        }

        private void RefreshAll()
        {
            // Sidebar thư viện
            MediaKind? filter = null;
            if (Sidebar.ChipPlaylist.IsChecked == true) filter = MediaKind.Playlist;
            else if (Sidebar.ChipAlbum.IsChecked == true) filter = MediaKind.Album;
            else if (Sidebar.ChipArtist.IsChecked == true) filter = MediaKind.Artist;
            Sidebar.LbLibrary.ItemsSource = BuildLibraryItems(filter);

            // Trang chủ
            var all = BuildLibraryItems(null);
            var artists = BuildGroups(MediaKind.Artist).Select(ToItem);
            homePage.Load(
                all,
                all.Take(5).ToList(),
                all.Skip(5).Concat(artists).Take(5).ToList(),
                allSongMaster.Count > 0);

            // Trang thư viện (đầy đủ: cả nghệ sĩ)
            libraryPage.Load(all.Concat(artists));

            // Trang đang mở
            if (currentPage == searchPage && TxtSearch.Text.Trim().Length > 0)
                RunSearch();
            else if (currentPage == detailPage)
                ReShowDetail();
        }

        private void ReShowDetail()
        {
            var cur = detailPage.Current;
            if (cur == null) return;

            Playlist? fresh = cur.Kind switch
            {
                MediaKind.Playlist => userPlaylists.Contains(cur) ? cur : null,
                MediaKind.Liked => BuildLiked(),
                MediaKind.Album => BuildGroups(MediaKind.Album).FirstOrDefault(p => p.Name == cur.Name),
                _ => BuildGroups(MediaKind.Artist).FirstOrDefault(p => p.Name == cur.Name)
            };

            if (fresh == null) Navigate(homePage);
            else detailPage.Show(fresh);
        }

        private void LbLibrary_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (e.OriginalSource is DependencyObject d &&
                ItemsControl.ContainerFromElement(Sidebar.LbLibrary, d) is ListBoxItem lbi &&
                lbi.DataContext is MediaItem item)
            {
                OpenMedia(item);
            }
        }

        private void LibChip_Click(object sender, RoutedEventArgs e)
        {
            // Chỉ một chip được chọn; bấm lại để bỏ lọc
            var clicked = (ToggleButton)sender;
            bool on = clicked.IsChecked == true;
            Sidebar.ChipPlaylist.IsChecked = false;
            Sidebar.ChipAlbum.IsChecked = false;
            Sidebar.ChipArtist.IsChecked = false;
            clicked.IsChecked = on;
            RefreshAll();
        }

        #endregion

        // =====================================================================
        //  PLAYLIST / YÊU THÍCH / XÓA
        // =====================================================================
        #region Playlist actions

        private void BtnAddMenu_Click(object sender, RoutedEventArgs e)
        {
            var menu = new ContextMenu
            {
                Style = (Style)FindResource("DarkContextMenu"),
                PlacementTarget = Sidebar.BtnAddMenu,
                Placement = PlacementMode.Bottom
            };

            void Add(string header, Action action)
            {
                var mi = new MenuItem { Header = header };
                mi.Click += (_, _) => action();
                menu.Items.Add(mi);
            }

            Add("Tạo danh sách phát mới", () => CreatePlaylistFlow(openAfter: true));
            Add("Nhập thư mục nhạc (MP3)", () => BtnImportFolder_Click(this, new RoutedEventArgs()));
            Add("Nhập file MP3", ImportFilesFlow);
            menu.IsOpen = true;
        }

        private Playlist? CreatePlaylistFlow(bool openAfter)
        {
            var dlg = new AddPlaylistDialog { Owner = this };
            if (dlg.ShowDialog() != true) return null;

            var pl = new Playlist
            {
                PlaylistId = userPlaylists.Count == 0 ? 1 : userPlaylists.Max(p => p.PlaylistId) + 1,
                Name = dlg.PlaylistName,
                Description = dlg.PlaylistDescription,
                Owner = UserProfile.Current.DisplayName,
                Kind = MediaKind.Playlist,
                CreatedAt = DateTime.Now
            };
            userPlaylists.Add(pl);
            RefreshAll();

            if (openAfter) OpenPlaylist(pl);
            return pl;
        }

        private void AddSongToPlaylistFlow(Song song)
        {
            var dlg = new ChoosePlaylistDialog(userPlaylists) { Owner = this };
            if (dlg.ShowDialog() != true) return;

            Playlist? target = dlg.CreateNew ? CreatePlaylistFlow(openAfter: false) : dlg.Selected;
            if (target == null) return;

            if (target.Songs.Contains(song))
            {
                MessageBox.Show($"Bài hát đã có trong “{target.Name}”.", "Spotwifi",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            target.Songs.Add(song);
            RefreshAll();
        }

        private void DeletePlaylist(Playlist playlist)
        {
            var r = MessageBox.Show($"Xóa danh sách phát “{playlist.Name}”?", "Xóa danh sách phát",
                MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (r != MessageBoxResult.Yes) return;

            userPlaylists.Remove(playlist);
            Navigate(homePage);
            RefreshAll();
        }

        private void ToggleFavorite(Song song)
        {
            song.IsFavorite = !song.IsFavorite;
            UpdateLikeUi();
            nowPlayingPage.RefreshLike();
            RefreshAll();
        }

        private void BtnLike_Click(object sender, RoutedEventArgs e)
        {
            if (currentSong != null) ToggleFavorite(currentSong);
        }

        private void UpdateLikeUi()
        {
            if (currentSong == null)
            {
                PlayerBar.BtnLike.Visibility = Visibility.Collapsed;
                return;
            }
            PlayerBar.BtnLike.Visibility = Visibility.Visible;
            PlayerBar.BtnLike.Content = currentSong.IsFavorite ? "\uEB52" : "\uEB51";
            PlayerBar.BtnLike.Foreground = currentSong.IsFavorite ? GreenBrush : GrayBrush;
        }

        private void RemoveSong(Song song)
        {
            var ctx = currentPage == detailPage ? detailPage.Current : null;

            if (ctx != null && ctx.Kind == MediaKind.Playlist)
            {
                ctx.Songs.Remove(song);
            }
            else if (ctx != null && ctx.Kind == MediaKind.Liked)
            {
                song.IsFavorite = false;
                UpdateLikeUi();
            }
            else
            {
                var r = MessageBox.Show($"Xóa “{song.Title}” khỏi thư viện?\n(File MP3 trên máy không bị xóa.)",
                    "Xóa bài hát", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (r != MessageBoxResult.Yes) return;

                allSongMaster.Remove(song);
                playbackList.Remove(song);
                shuffledSongs.Remove(song);
                foreach (var pl in userPlaylists) pl.Songs.Remove(song);
            }
            RefreshAll();
        }

        #endregion

        // =====================================================================
        //  NHẬP NHẠC
        // =====================================================================
        #region Import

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

        private void BtnImportFolder_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFolderDialog { Title = "Chọn thư mục chứa file nhạc MP3" };
            if (dialog.ShowDialog() != true) return;

            string[] files = Directory.GetFiles(dialog.FolderName, "*.mp3", SearchOption.AllDirectories);
            ImportFiles(files);
        }

        private void ImportFilesFlow()
        {
            var dialog = new OpenFileDialog
            {
                Title = "Chọn file nhạc MP3",
                Filter = "File MP3 (*.mp3)|*.mp3",
                Multiselect = true
            };
            if (dialog.ShowDialog() != true) return;
            ImportFiles(dialog.FileNames);
        }

        private void ImportFiles(IEnumerable<string> files)
        {
            int countAdded = 0;
            var tagLibService = new TagLibService();

            foreach (string file in files)
            {
                if (allSongMaster.Any(s => s.FilePath.Equals(file, StringComparison.OrdinalIgnoreCase)))
                    continue;

                try
                {
                    var metadata = tagLibService.ReadMetaData(file);

                    var song = new Song
                    {
                        Id = TaoMaBaiHatMoi(),
                        Title = !string.IsNullOrWhiteSpace(metadata.Title) ? metadata.Title : Path.GetFileNameWithoutExtension(file),
                        Artist = !string.IsNullOrWhiteSpace(metadata.Artist) ? metadata.Artist : "Unknown Artist",
                        Album = !string.IsNullOrWhiteSpace(metadata.Album) ? metadata.Album : "Unknown Album",
                        Duration = TimeSpan.FromSeconds(metadata.DurationSeconds),
                        FilePath = metadata.FilePath,
                        CoverImagePath = metadata.CoverImagePath,
                        CoverImage = LoadCoverImage(metadata.CoverImagePath)
                    };

                    allSongMaster.Add(song);
                    countAdded++;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Không thể đọc file:\n{file}\n\nLỗi: {ex.Message}");
                }
            }

            if (countAdded > 0)
            {
                if (playbackList.Count == 0) playbackList = allSongMaster.ToList();
                RefreshAll();
                MessageBox.Show($"Đã nhập thành công {countAdded} bài hát!", "Thông báo",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private BitmapImage? LoadCoverImage(string? imagePath)
        {
            if (string.IsNullOrWhiteSpace(imagePath) || !File.Exists(imagePath))
                return null;

            try
            {
                var bitmap = new BitmapImage();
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

        #endregion

        // =====================================================================
        //  TÌM KIẾM
        // =====================================================================
        #region Search

        private void TxtSearch_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            if (currentPage == searchPage) return;

            if (TxtSearch.Text.Trim().Length == 0) searchPage.ShowBrowse();
            else RunSearch();
            Navigate(searchPage);
        }

        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!IsLoaded && currentPage == null) return;

            if (TxtSearch.Text.Trim().Length == 0)
            {
                searchPage.ShowBrowse();
                return;
            }

            RunSearch();
            if (currentPage != searchPage) Navigate(searchPage);
        }

        private void RunSearch()
        {
            string keyword = TxtSearch.Text.Trim();
            string k = keyword.ToLower();

            var filtered = allSongMaster.Where(s =>
                (s.Title != null && s.Title.ToLower().Contains(k)) ||
                (s.Artist != null && s.Artist.ToLower().Contains(k)) ||
                (s.Album != null && s.Album.ToLower().Contains(k)));

            searchPage.ShowResults(keyword, filtered);
        }

        #endregion

        // =====================================================================
        //  PHÁT NHẠC
        // =====================================================================
        #region Player controls

        private static string FormatTime(TimeSpan t) => t.ToString(@"m\:ss");

        /// <summary>Phát bài hát trong ngữ cảnh một danh sách (playlist, album, kết quả tìm kiếm...).</summary>
        private void PlayFrom(Song song, IEnumerable<Song> list, string context)
        {
            playbackList = list.ToList();
            if (!playbackList.Contains(song)) playbackList.Add(song);
            playbackContext = context;
            if (isShuffle) TaoDanhSachShuffle(song);
            PlaySong(song);
        }

        private void PlaySong(Song song)
        {
            if (!File.Exists(song.FilePath))
            {
                MessageBox.Show("Không tìm thấy file nhạc tại đường dẫn này!", "Lỗi",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (currentSong != null) currentSong.IsPlaying = false;
            currentSong = song;
            song.IsPlaying = true;

            mediaPlayer.Open(new Uri(song.FilePath));
            mediaPlayer.Play();
            isPlaying = true;
            PlayerBar.BtnPlayPause.Content = "\uE769"; // Pause

            // Thanh player dưới
            PlayerBar.TxtCurrentTitle.Text = song.Title;
            PlayerBar.TxtCurrentArtist.Text = song.Artist;
            PlayerBar.TxtTotalTime.Text = song.DurationDisplay;
            PlayerBar.TxtCurrentTime.Text = "0:00";
            PlayerBar.PlayerCoverBrush.ImageSource = song.CoverImage ?? (ImageSource)FindResource("DefaultVinylCover");

            PlayerBar.SliderProgress.Minimum = 0;
            PlayerBar.SliderProgress.Maximum = Math.Max(1, song.Duration.TotalSeconds);
            PlayerBar.SliderProgress.Value = 0;

            progressTimer.Start();

            UpdateLikeUi();
            UpdateNowPlayingPage();
        }

        private List<Song> ActiveQueue() => isShuffle && shuffledSongs.Count > 0 ? shuffledSongs : playbackList;

        private void UpdateNowPlayingPage()
        {
            var queue = ActiveQueue();
            IEnumerable<Song> upcoming = Enumerable.Empty<Song>();
            if (currentSong != null)
            {
                int idx = queue.IndexOf(currentSong);
                upcoming = queue.Skip(idx + 1).ToList();
            }
            nowPlayingPage.Update(currentSong, upcoming, playbackContext);
        }

        private void BtnPlayPause_Click(object sender, RoutedEventArgs e)
        {
            if (currentSong == null)
            {
                if (allSongMaster.Count > 0)
                    PlayFrom(allSongMaster[0], allSongMaster, "Thư viện");
                return;
            }

            if (isPlaying)
            {
                mediaPlayer.Pause();
                isPlaying = false;
                PlayerBar.BtnPlayPause.Content = "\uE768"; // Play
                progressTimer.Stop();
            }
            else
            {
                mediaPlayer.Play();
                isPlaying = true;
                PlayerBar.BtnPlayPause.Content = "\uE769";
                progressTimer.Start();
            }
        }

        private void BtnNext_Click(object sender, RoutedEventArgs e)
        {
            var targetList = ActiveQueue();
            if (targetList.Count == 0 || currentSong == null) return;

            int currentIndex = targetList.IndexOf(currentSong);
            if (currentIndex == -1) currentIndex = 0;

            int nextIndex = (currentIndex + 1) % targetList.Count;
            PlaySong(targetList[nextIndex]);
        }

        private void BtnPrev_Click(object sender, RoutedEventArgs e)
        {
            var targetList = ActiveQueue();
            if (targetList.Count == 0 || currentSong == null) return;

            int currentIndex = targetList.IndexOf(currentSong);
            if (currentIndex == -1) currentIndex = 0;

            int prevIndex = (currentIndex - 1 + targetList.Count) % targetList.Count;
            PlaySong(targetList[prevIndex]);
        }

        private void MediaPlayer_MediaEnded(object? sender, EventArgs e)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                if (currentSong == null || playbackList.Count == 0) return;

                // 1. Repeat One: phát lại chính bài hiện tại
                if (repeatMode == RepeatMode.One)
                {
                    mediaPlayer.Position = TimeSpan.Zero;
                    mediaPlayer.Play();
                    PlayerBar.SliderProgress.Value = 0;
                    PlayerBar.TxtCurrentTime.Text = "0:00";
                    return;
                }

                var targetList = ActiveQueue();
                int currentIndex = targetList.IndexOf(currentSong);

                // 2. No Repeat: nếu đang ở bài cuối thì dừng hẳn
                if (repeatMode == RepeatMode.None && currentIndex >= targetList.Count - 1)
                {
                    mediaPlayer.Stop();
                    isPlaying = false;
                    PlayerBar.BtnPlayPause.Content = "\uE768";
                    progressTimer.Stop();
                    PlayerBar.SliderProgress.Value = 0;
                    PlayerBar.TxtCurrentTime.Text = "0:00";
                    return;
                }

                // 3. Còn bài tiếp theo -> chuyển bài kế tiếp
                BtnNext_Click(this, new RoutedEventArgs());
            });
        }

        private void ProgressTimer_Tick(object? sender, EventArgs e)
        {
            if (!isUserDraggingSlider && DateTime.UtcNow >= ignoreTimerUntil && mediaPlayer.NaturalDuration.HasTimeSpan)
            {
                PlayerBar.SliderProgress.Value = mediaPlayer.Position.TotalSeconds;
                PlayerBar.TxtCurrentTime.Text = FormatTime(mediaPlayer.Position);
            }
        }

        private void Slider_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            isUserDraggingSlider = true;
            progressTimer.Stop();
        }

        private void Slider_PreviewMouseUp(object sender, MouseButtonEventArgs e) => SeekToCurrentSlider();

        private void Slider_LostMouseCapture(object sender, MouseEventArgs e) => SeekToCurrentSlider();

        private void SliderProgress_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (isUserDraggingSlider)
                PlayerBar.TxtCurrentTime.Text = FormatTime(TimeSpan.FromSeconds(PlayerBar.SliderProgress.Value));
        }

        private void SeekToCurrentSlider()
        {
            if (!isUserDraggingSlider) return;

            isUserDraggingSlider = false;
            SeekToSeconds(PlayerBar.SliderProgress.Value);

            if (isPlaying)
                progressTimer.Start();
        }

        private void SeekToSeconds(double seconds)
        {
            double clamped = Math.Clamp(seconds, 0, PlayerBar.SliderProgress.Maximum);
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

            PlayerBar.SliderProgress.Value = clamped;
            PlayerBar.TxtCurrentTime.Text = FormatTime(targetPos);

            // Chờ ~800ms cho MediaPlayer seek xong
            ignoreTimerUntil = DateTime.UtcNow.AddMilliseconds(800);
        }

        private void BtnMute_Click(object sender, RoutedEventArgs e)
        {
            if (!isMuted)
            {
                if (PlayerBar.SliderVolume.Value > 0)
                    previousVolume = PlayerBar.SliderVolume.Value;

                PlayerBar.SliderVolume.Value = 0;
            }
            else
            {
                PlayerBar.SliderVolume.Value = previousVolume > 0 ? previousVolume : 0.7;
            }
        }

        private void SliderVolume_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (mediaPlayer == null) return;
            mediaPlayer.Volume = PlayerBar.SliderVolume.Value;

            // Sự kiện có thể bắn lúc InitializeComponent() chưa tạo xong PlayerBar.BtnMute
            if (PlayerBar.BtnMute == null) return;
            if (PlayerBar.SliderVolume.Value <= 0)
            {
                isMuted = true;
                PlayerBar.BtnMute.Content = "\uE74F"; // Mute
                PlayerBar.BtnMute.ToolTip = "Bật tiếng";
            }
            else
            {
                isMuted = false;
                previousVolume = PlayerBar.SliderVolume.Value;
                PlayerBar.BtnMute.Content = "\uE767"; // Volume
                PlayerBar.BtnMute.ToolTip = "Tắt tiếng";
            }
        }

        #endregion

        #region Shuffle Logic

        /// <summary>Trộn danh sách đang phát theo Fisher-Yates; bài đang phát (hoặc bài chỉ định) nằm đầu.</summary>
        private void TaoDanhSachShuffle(Song? first = null)
        {
            if (playbackList.Count == 0) return;

            Song? head = first ?? currentSong;
            shuffledSongs = new List<Song>(playbackList);
            if (head != null) shuffledSongs.Remove(head);

            int n = shuffledSongs.Count;
            while (n > 1)
            {
                n--;
                int k = rng.Next(n + 1);
                (shuffledSongs[k], shuffledSongs[n]) = (shuffledSongs[n], shuffledSongs[k]);
            }

            if (head != null) shuffledSongs.Insert(0, head);
        }

        private void BtnShuffle_Click(object sender, RoutedEventArgs e)
        {
            isShuffle = !isShuffle;

            if (isShuffle)
            {
                TaoDanhSachShuffle();
                PlayerBar.BtnShuffle.Foreground = GreenBrush;
            }
            else
            {
                shuffledSongs.Clear();
                PlayerBar.BtnShuffle.Foreground = GrayBrush;
            }

            if (currentSong != null) UpdateNowPlayingPage();
        }

        #endregion

        #region Repeat Logic

        private void BtnRepeat_Click(object sender, RoutedEventArgs e)
        {
            repeatMode = repeatMode == RepeatMode.None ? RepeatMode.One : RepeatMode.None;

            if (repeatMode == RepeatMode.None)
            {
                PlayerBar.BtnRepeat.Content = "\uE8EE";
                PlayerBar.BtnRepeat.Foreground = GrayBrush;
                PlayerBar.BtnRepeat.ToolTip = "Chế độ lặp: Tắt";
            }
            else
            {
                PlayerBar.BtnRepeat.Content = "\uE8ED"; // Repeat one
                PlayerBar.BtnRepeat.Foreground = GreenBrush;
                PlayerBar.BtnRepeat.ToolTip = "Chế độ lặp: 1 bài";
            }
        }

        #endregion

        // =====================================================================
        //  PHÍM TẮT
        // =====================================================================
        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            // Không chặn phím khi người dùng đang nhập chữ
            if (Keyboard.FocusedElement is TextBox || Keyboard.FocusedElement is PasswordBox)
                return;

            switch (e.Key)
            {
                case Key.Space:
                    BtnPlayPause_Click(this, new RoutedEventArgs());
                    e.Handled = true;
                    break;

                case Key.Left:
                case Key.Right:
                    if (currentSong == null) return;

                    double delta = (e.Key == Key.Right) ? 5.0 : -5.0;
                    double currentSec = DateTime.UtcNow < ignoreTimerUntil
                        ? PlayerBar.SliderProgress.Value
                        : mediaPlayer.Position.TotalSeconds;

                    SeekToSeconds(currentSec + delta);
                    e.Handled = true;
                    break;

                case Key.Up:
                case Key.Down:
                    double volStep = (e.Key == Key.Up) ? 0.05 : -0.05;
                    PlayerBar.SliderVolume.Value = Math.Clamp(PlayerBar.SliderVolume.Value + volStep, 0.0, 1.0);
                    e.Handled = true;
                    break;
            }
        }
    }
}
