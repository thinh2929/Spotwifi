using System.Windows.Controls;

namespace Spotwifi.Views.UserControls
{
    /// <summary>
    /// Thanh Player cố định phía dưới: bài đang phát, nút điều khiển, seek bar và âm lượng.
    /// Các control bên trong (BtnPlayPause, SliderProgress, SliderVolume...) để MainWindow gắn sự kiện.
    /// </summary>
    public partial class UcPlayerBottom : UserControl
    {
        public UcPlayerBottom()
        {
            InitializeComponent();
        }
    }
}
