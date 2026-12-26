using System.Windows.Controls;

namespace Spotwifi.Views.UserControls
{
    /// <summary>
    /// Sidebar trái "Thư viện của bạn": tiêu đề, nút +, chip lọc và danh sách thư viện.
    /// Các control bên trong (LbLibrary, ChipPlaylist, BtnAddMenu...) để MainWindow gắn sự kiện.
    /// </summary>
    public partial class UcSidebar : UserControl
    {
        public UcSidebar()
        {
            InitializeComponent();
        }
    }
}



