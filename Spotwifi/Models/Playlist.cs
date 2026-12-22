using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Media;

namespace Spotwifi.Models
{
    public enum MediaKind { Playlist, Album, Artist, Liked }

    /// <summary>
    /// Danh sách bài hát dùng chung cho: Playlist của người dùng, Album, Nghệ sĩ và "Bài hát đã thích".
    /// (Hiện lưu trong bộ nhớ; thành viên 1 sẽ nối với bảng Playlists / Playlist_Songs.)
    /// </summary>
    public class Playlist
    {
        public int PlaylistId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Owner { get; set; } = string.Empty;
        public MediaKind Kind { get; set; } = MediaKind.Playlist;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public ObservableCollection<Song> Songs { get; set; } = new ObservableCollection<Song>();

        public ImageSource? Cover => Songs.FirstOrDefault(s => s.CoverImage != null)?.CoverImage;

        public string KindLabel => Kind switch
        {
            MediaKind.Album => "Album",
            MediaKind.Artist => "Nghệ sĩ",
            MediaKind.Liked => "Danh sách phát",
            _ => "Danh sách phát công khai"
        };

        public string StatsText
        {
            get
            {
                var total = TimeSpan.FromSeconds(Songs.Sum(s => s.Duration.TotalSeconds));
                string time = total.TotalHours >= 1
                    ? $"{(int)total.TotalHours} giờ {total.Minutes} phút"
                    : $"{total.Minutes} phút {total.Seconds} giây";
                return $"{Songs.Count} bài hát, {time}";
            }
        }
    }

    /// <summary>Một ô hiển thị (card / dòng thư viện) trỏ tới một Playlist.</summary>
    public class MediaItem
    {
        public string Title { get; set; } = string.Empty;
        public string Subtitle { get; set; } = string.Empty;
        public string TypeText { get; set; } = string.Empty;
        public string Creator { get; set; } = string.Empty;
        public string SavedText { get; set; } = string.Empty;
        public ImageSource? Cover { get; set; }
        public MediaKind Kind { get; set; }
        public Playlist Source { get; set; } = null!;
        public bool IsLiked => Kind == MediaKind.Liked;
    }

    public class UserProfile
    {
        public static UserProfile Current { get; } = new UserProfile();

        public string DisplayName { get; set; } = "Linh Nguyễn";
        public string Email { get; set; } = "linh.nguyen@example.com";
        public string Initial => string.IsNullOrWhiteSpace(DisplayName) ? "?" : DisplayName.Trim().Substring(0, 1).ToUpper();
        public string FirstName
        {
            get
            {
                var parts = DisplayName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                return parts.Length == 0 ? DisplayName : parts[^1];
            }
        }
    }
}
