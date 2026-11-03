using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using NachoConverter;
using NachoVC.Assets;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using Windows.ApplicationModel.DataTransfer;
using Windows.Foundation;
using Windows.Foundation.Collections;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace NachoVC
{
    /// <summary>
    /// An empty window that can be used on its own or navigated to within a Frame.
    /// </summary>
    /// 

    
    public sealed partial class MainWindow : Window
    {
        public MainWindow()
        {
            AppWindow.Resize(new Windows.Graphics.SizeInt32(1200, 700));
            var presenter = AppWindow.Presenter as OverlappedPresenter;
            ExtendsContentIntoTitleBar = true;
            if (presenter != null)
            {
                presenter.IsResizable = false;
                presenter.IsMaximizable = false;
            }
            InitializeComponent();
            if (!Directory.Exists(Path.Combine(AppContext.BaseDirectory, "Assets", "Temp")))
            {
                Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "Assets", "Temp"));
            }
            AppWindow.Closing += AppWindow_Closing;
        }

        string FPath = Path.Combine(AppContext.BaseDirectory,"Assets","ffmpeg","bin");
        
        HashSet<string> videoSuffix = new(StringComparer.OrdinalIgnoreCase)
        {
            ".mp4",".mkv",".avi",".mov",".wmv",".flv",".webm",".m4v",".mpeg",".mpg",".3gp",".ts",".mts",".m2ts",
            ".vob",".ogv",".rm",".rmvb",".asf",".divx",".f4v",".mxf",".m2v",".3g2"
        };
        HashSet<string> audioSuffix = new(StringComparer.OrdinalIgnoreCase)
        {
            ".mp3",".aac",".opus",".vorbis",".ac3",".eac3",".dts",".truehd",".mlp",".flac",".alac",".ape",".wav",
            ".aiff",".pcm_s16le",".pcm_s24le",".pcm_s32le",".wma",".mp2",".amr_nb",".amr_wb"
        };

        private void AppWindow_Closing(AppWindow sender, AppWindowClosingEventArgs args)
        {
            string tempPath = Path.Combine(AppContext.BaseDirectory, "Assets", "Temp");

            if (Directory.Exists(tempPath))
            {
                Directory.Delete(tempPath, true);
            }
        }

        private void PathTextBox_DragOver(object sender, DragEventArgs e)
        {
            if (e.DataView.Contains(StandardDataFormats.StorageItems))
            {
                e.AcceptedOperation = DataPackageOperation.Copy;
                e.Handled = true;
            }
        }

        private async void PathTextBox_Drop(object sender, DragEventArgs e)
        {
            if (!e.DataView.Contains(StandardDataFormats.StorageItems))
                return;

            var items = await e.DataView.GetStorageItemsAsync();
            if (items.Count == 0) return;
            if (videoSuffix.Contains(Path.GetExtension(items[0].Path)))
            {
                
                StatusText.Text = "Status: Loading";
                string GUID = $"{Guid.NewGuid():N}";
                File.WriteAllText(Path.Combine(AppContext.BaseDirectory,"GUID.txt"),GUID);
                File.WriteAllText(Path.Combine(AppContext.BaseDirectory,"Path.txt"), items[0].Path);
                NachoConvert nachoDLL = new(FPath,GUID);

                Task<int> infoTask = nachoDLL.GetMediaInfoAsync(items[0].Path);
                Task<int> coverTask = nachoDLL.GetThumbnailAsync(items[0].Path);

                int[] results = await Task.WhenAll(infoTask, coverTask);

                int infoResult = results[0];
                int coverResult = results[1];

                if (infoResult == 0 && coverResult == 0)
                {
                    HomeButton.IsChecked = false;
                    MKVButton.IsChecked = false;
                    VideoButton.IsChecked = true;
                    MainFrame.Navigate(typeof(Video),this);
                    StatusText.Text = "Status: Ready";
                }
                
            }
            else if (audioSuffix.Contains(Path.GetExtension(items[0].Path)))
            {
                MainFrame.Navigate(typeof(Audio));
                StatusText.Text = "Status: Ready";
            }
            else
            {
                HomeButton.IsChecked = false;
                MKVButton.IsChecked = false;
                VideoButton.IsChecked = false;
                MainFrame.Navigate(typeof(Error));
                StatusText.Text = "Status: Error ❌";
            }
            PathTextBox.Text = items[0].Path;

        }

        private void HomeButton_Click(object sender, RoutedEventArgs e)
        {
            HomeButton.IsChecked = true;
            if (MKVButton is null || VideoButton is null)
                return;
            MKVButton.IsChecked = false;
            VideoButton.IsChecked = false;
            MainFrame.Navigate(typeof(Home));
        }

        private void MKVButton_Click(object sender, RoutedEventArgs e)
        {
            HomeButton.IsChecked = false;
            VideoButton.IsChecked = false;
            MKVButton.IsChecked = true;
            MainFrame.Navigate(typeof(MKV));
        }

    }
}
