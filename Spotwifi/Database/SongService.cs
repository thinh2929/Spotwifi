using Spotwifi.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using System.Security.RightsManagement;

namespace Spotwifi.Database
{
    public class SongService
    {
        public List<Song> GetAllSongs()
        {
            // Gọi Stored Procedure lấy toàn bộ bài hát
            DataTable dt = DatabaseHelper.ExecuteQuery(
                "EXEC dbo.sp_GetAllSongs;"
            );

            // Danh sách chứa các bài hát lấy từ Database
            List<Song> songs = new List<Song>();

            // Duyệt từng dòng dữ liệu
            foreach (DataRow row in dt.Rows)
            {
                string filePath = Convert.ToString(row["FilePath"]) ?? "";

                Song song = new Song
                {
                    Id = Convert.ToString(row["Id"]) ?? "",

                    Title = string.IsNullOrWhiteSpace(Convert.ToString(row["Title"]))
                            ? Path.GetFileNameWithoutExtension(filePath)
                            : Convert.ToString(row["Title"])!,

                    Artist = string.IsNullOrWhiteSpace(Convert.ToString(row["Artist"]))
                             ? "Unknown Artist"
                             : Convert.ToString(row["Artist"])!,

                    Album = string.IsNullOrWhiteSpace(Convert.ToString(row["Album"]))
                            ? "Unknown Album"
                            : Convert.ToString(row["Album"])!,

                    Duration = TimeSpan.FromSeconds(
                        Convert.ToInt32(row["DurationSeconds"])
                    ),

                    FilePath = filePath,

                    CoverImagePath = row.IsNull("CoverImagePath")
                                     ? null
                                     : Convert.ToString(row["CoverImagePath"]),

                    DateAdded = Convert.ToDateTime(row["DateAdded"])
                };

                // Thêm đối tượng Song vào danh sách
                songs.Add(song);
            }

            return songs;
        }

        // Phương thức thêm 1 bài hát
        public int InsertSong(Song song)
        {
            // Kiểm tra bài hát đã tồn tại trong Database chưa
            string checkSql = "SELECT COUNT(*) FROM Songs WHERE FilePath = @FilePath";

            SqlParameter[] checkParameters = {
                new SqlParameter("@FilePath", SqlDbType.NVarChar, 1000)
                {
                    Value = song.FilePath
                }
            };

            int exists = Convert.ToInt32(
                DatabaseHelper.ExecuteScalar(checkSql, checkParameters)
            );

            // Nếu đã tồn tại thì không thêm nữa
            if (exists > 0)
            {
                return 0;
            }

            // Gọi Stored Procedure để thêm bài hát
            string sql = "EXEC sp_InsertSong @Id, @Title, @Artist, @Album, @DurationSeconds, @FilePath, @CoverImagePath";

            SqlParameter[] parameters = {
                new SqlParameter("@Id", SqlDbType.NVarChar, 10)
                {
                    Value = song.Id
                },

                new SqlParameter("@Title", SqlDbType.NVarChar, 255)
                {
                    Value = song.Title
                },

                new SqlParameter("@Artist", SqlDbType.NVarChar, 255)
                {
                    Value = song.Artist
                },

                new SqlParameter("@Album", SqlDbType.NVarChar, 255)
                {
                    Value = song.Album
                },

                new SqlParameter("@DurationSeconds", SqlDbType.Int)
                {
                    Value = (int)song.Duration.TotalSeconds
                },

                new SqlParameter("@FilePath", SqlDbType.NVarChar, 1000)
                {
                    Value = song.FilePath
                },

                new SqlParameter("@CoverImagePath", SqlDbType.NVarChar, 1000)
                {
                    Value = (object?)song.CoverImagePath ?? DBNull.Value
                }
            };

            return DatabaseHelper.ExecuteNonQuery(sql, parameters);
        }

        // Phương thức thêm nhiều bài hát 
        public int InsertSongs(List<Song> songs)
        {
            int totalInserted = 0;

            foreach (Song song in songs)
            {
                totalInserted += InsertSong(song);
            }

            return totalInserted;
        }

        public int DeleteSong(string songId)
        {
            string sql = "EXEC sp_DeleteSong @Id";

            SqlParameter[] parameters =
            {
                new SqlParameter("@Id", SqlDbType.NVarChar, 10)
                {
                    Value = songId
                }
            };

            return DatabaseHelper.ExecuteNonQuery(sql, parameters);
        }

        public int ToggleFavorite(string songId, bool isFavorite)
        {
            string sql = "EXEC sp_ToggleFavorite @SongId, @IsFavorite";

            SqlParameter[] parameters = {
                new SqlParameter("@SongId", SqlDbType.NVarChar, 10)
                {
                    Value = songId
                },

                new SqlParameter("@IsFavorite", SqlDbType.Bit)
                {
                    Value = isFavorite
                }
            };
            return DatabaseHelper.ExecuteNonQuery(sql, parameters);
        }

        public List<Song> GetFavoriteSongs()
        {
            // Gọi Stored Procedure lấy bài hát yêu thích
            DataTable dt = DatabaseHelper.ExecuteQuery(
                "EXEC sp_GetFavoriteSongs;"
            );

            List<Song> songs = new List<Song>();

            // Chuyển từng dòng dữ liệu thành đối tượng Song
            foreach (DataRow row in dt.Rows)
            {
                string filePath = Convert.ToString(row["FilePath"]) ?? "";

                Song song = new Song
                {
                    Id = Convert.ToString(row["Id"]) ?? "",

                    Title = string.IsNullOrWhiteSpace(Convert.ToString(row["Title"]))
                            ? Path.GetFileNameWithoutExtension(filePath)
                            : Convert.ToString(row["Title"])!,

                    Artist = string.IsNullOrWhiteSpace(Convert.ToString(row["Artist"]))
                             ? "Unknown Artist"
                             : Convert.ToString(row["Artist"])!,

                    Album = string.IsNullOrWhiteSpace(Convert.ToString(row["Album"]))
                            ? "Unknown Album"
                            : Convert.ToString(row["Album"])!,

                    Duration = TimeSpan.FromSeconds(
                        Convert.ToInt32(row["DurationSeconds"])
                    ),

                    FilePath = filePath,

                    CoverImagePath = row.IsNull("CoverImagePath")
                                     ? null
                                     : Convert.ToString(row["CoverImagePath"]),

                    DateAdded = Convert.ToDateTime(row["DateAdded"])
                };

                songs.Add(song);
            }
            return songs;
        }

        public int CreatePlaylist(string name, string? description)
        {
            string sql = "EXEC sp_CreatePlaylist @Name, @Description";

            SqlParameter[] parameters = {
                new SqlParameter("@Name", SqlDbType.NVarChar, 255)
                {
                    Value = name
                },

                new SqlParameter("@Description", SqlDbType.NVarChar, 500)
                {
                    Value = (object?)description ?? DBNull.Value
                }
            };
            return Convert.ToInt32(
                DatabaseHelper.ExecuteScalar(sql, parameters)
            );
        }

        public int DeletePlaylist(int playlistId)
        {
            string sql = "EXEC sp_DeletePlaylist @PlaylistId";

            SqlParameter[] parameters =
            {
                new SqlParameter("@PlaylistId", SqlDbType.Int)
                {
                    Value = playlistId
                }
            };

            return DatabaseHelper.ExecuteNonQuery(sql, parameters);
        }

        public int AddSongToPlaylist(int playlistId, string songId)
        {
            string sql = "EXEC sp_AddSongToPlaylist @PlaylistId, @SongId";

            SqlParameter[] parameters =
            {
                new SqlParameter("@Playlistid", SqlDbType.Int)
                {
                    Value = playlistId
                },

                new SqlParameter("@SongId", SqlDbType.NVarChar, 10)
                {
                    Value = songId
                }
            };
            return DatabaseHelper.ExecuteNonQuery(sql, parameters);
        }

        public int DeleteSongFromPlaylist(int playlistId, string songId)
        {
            string sql = "EXEC sp_DeleteSongFromPlaylist @PlaylistId, @SongId";

            SqlParameter[] parameters =
            {
                new SqlParameter("@PlaylistId", SqlDbType.Int)
                {
                    Value = playlistId
                },

                new SqlParameter("@SongId", SqlDbType.NVarChar, 10)
                {
                    Value = songId
                }
            };
            return DatabaseHelper.ExecuteNonQuery(sql, parameters);
        }

        public List<Song> GetSongsByPlaylistId(int playlistId)
        {
            string sql = "EXEC sp_GetSongsByPlaylistId @PlaylistId";

            SqlParameter[] parameters =
            {
                new SqlParameter("@PlaylistId", SqlDbType.Int)
                {
                    Value = playlistId
                }
            };

            // Lấy dữ liệu từ Database
            DataTable dt = DatabaseHelper.ExecuteQuery(sql, parameters);
            List<Song> songs = new List<Song>();

            //Chuyển từng dòng dữ liệu thành đối tượng Song
            foreach (DataRow row in dt.Rows)
            {
                string filePath = Convert.ToString(row["FilePath"]) ?? "";

                Song song = new Song
                {
                    Id = Convert.ToString(row["Id"]) ?? "",

                    Title = string.IsNullOrWhiteSpace(Convert.ToString(row["Title"]))
                            ? Path.GetFileNameWithoutExtension(filePath)
                            : Convert.ToString(row["Title"])!,

                    Artist = string.IsNullOrWhiteSpace(Convert.ToString(row["Artist"]))
                             ? "Unknown Artist"
                             : Convert.ToString(row["Artist"])!,

                    Album = string.IsNullOrWhiteSpace(Convert.ToString(row["Album"]))
                            ? "Unknown Album"
                            : Convert.ToString(row["Album"])!,

                    Duration = TimeSpan.FromSeconds(
                        Convert.ToInt32(row["DurationSeconds"])
                    ),

                    FilePath = filePath,

                    CoverImagePath = row.IsNull("CoverImagePath")
                                     ? null
                                     : Convert.ToString(row["CoverImagePath"]),

                    DateAdded = Convert.ToDateTime(row["DateAdded"])
                };
                songs.Add(song);
            }
            return songs;
        }
    }
}

