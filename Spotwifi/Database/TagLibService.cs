using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using TagLib;

namespace Spotwifi.Database
{
    public class TagLibService
    {
        public List<string> SelectMp3Files()
        {
            OpenFileDialog openFileDialog =
                new OpenFileDialog();

            openFileDialog.Filter =
                "MP3 Files (*.mp3)|*.mp3";

            openFileDialog.Multiselect = true;

            bool? result =
                openFileDialog.ShowDialog();

            if (result == true)
            {
                return openFileDialog.FileNames.ToList();
            }

            return new List<string>();
        }

        public string? SelectFolder()
        {
            OpenFolderDialog dialog = new OpenFolderDialog();

            bool? result = dialog.ShowDialog();

            if (result == true)
            {
                MessageBox.Show(dialog.FolderName);
                return dialog.FolderName;
            }
            return null;
        }

        public List<string> GetMp3FilesFromFolder(string folderPath)
        {
            return Directory.GetFiles(folderPath, "*.mp3", SearchOption.AllDirectories).ToList();
        }

        public class SongMetadata
        {
            public string? Title { get; set; }

            public string? Artist { get; set; }

            public string? Album { get; set; }

            public int DurationSeconds { get; set; }

            public string FilePath { get; set; } = "";

            public string? CoverImagePath { get; set; }
        }

        public SongMetadata ReadMetaData(string filePath) 
        {
            //kiểm tra đường dẫn có bị trống ?
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("File path không được để trống !");
            }

            // Kiểm tra file có tồn tại ?
            if (!System.IO.File.Exists(filePath))
            {
                throw new FileNotFoundException("Không tìm thấy file MP3!", filePath);
            }

            // Đọc thông tin từ file MP3
            //Nên dùng using vì TagLib.File triển khai IDisposable,
            //nên cách này giúp đóng tài nguyên sau khi đọc xong
            using var audioFile = TagLib.File.Create(filePath);

            return new SongMetadata
            {
                Title = audioFile.Tag.Title,

                Artist = audioFile.Tag.FirstPerformer,

                Album = audioFile.Tag.Album,

                DurationSeconds = (int)audioFile.Properties.Duration.TotalSeconds,

                FilePath = filePath,

                CoverImagePath = SaveCoverImage(audioFile, filePath)
            };
        }

        public string? SaveCoverImage(TagLib.File audioFile, string sourcePath)
        {
            // Lấy danh sách ảnh nhúng trong file MP3
            var pictures = audioFile.Tag.Pictures;

            // Không có ảnh bìa
            if (pictures == null || pictures.Length == 0)
            {
                return null;
            }

            // Ưu tiên ảnh bìa trước (FrontCover)
            var picture = pictures.FirstOrDefault(
                p => p.Type == PictureType.FrontCover
            ) ?? pictures.FirstOrDefault();

            // Kiểm tra dữ liệu ảnh
            if (picture == null || picture.Data == null ||
                picture.Data.Count == 0)
            {
                return null;
            }

            // Lấy dữ liệu ảnh dưới dạng byte[]
            byte[] imageData = picture.Data.Data;

            // Xác định đuôi file theo định dạng ảnh
            string extension = picture.MimeType?.ToLowerInvariant() switch
            {
                "image/jpeg" => ".jpg",
                "image/png" => ".png",
                "image/gif" => ".gif",
                "image/bmp" => ".bmp",
                "image/tiff" => ".tiff",
                _ => ".img"
            };

            // Tạo thư mục lưu ảnh cache
            string cacheFolder = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "Spotwifi",
                "Covers"
            );

            Directory.CreateDirectory(cacheFolder);

            // Tạo tên file ảnh duy nhất
            string fileName =
                $"{Path.GetFileNameWithoutExtension(sourcePath)}_{Guid.NewGuid():N}{extension}";

            string coverPath = Path.Combine(cacheFolder, fileName);

            // Ghi dữ liệu ảnh xuống ổ cứng
            System.IO.File.WriteAllBytes(coverPath, imageData);

            return coverPath;
        }
    }
}
