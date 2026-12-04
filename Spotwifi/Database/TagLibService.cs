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
            public string Title { get; set; }

            public string Artist { get; set; }

            public string Album { get; set; }

            public int DurationSeconds { get; set; }

            public string FilePath { get; set; }
        }

        public SongMetadata ReadMetaData(string filePath) 
        {
            var audioFile = TagLib.File.Create(filePath);

            return new SongMetadata
            {
                Title = audioFile.Tag.Title,

                Artist = audioFile.Tag.FirstPerformer,

                Album = audioFile.Tag.Album,

                DurationSeconds = (int)audioFile.Properties.Duration.TotalSeconds, FilePath = filePath
            };
        }
    }
}
