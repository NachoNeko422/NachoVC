using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using NachoVC.Assets;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.ApplicationModel.DataTransfer;
using Windows.Foundation;
using Windows.Foundation.Collections;
using NachoConverter;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace NachoVC
{
    /// <summary>
    /// An empty window that can be used on its own or navigated to within a Frame.
    /// </summary>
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
            }
            InitializeComponent();
        }

        string ffprobePath = Path.Combine(AppContext.BaseDirectory,"Assets","ffmpeg","bin","ffprobe.exe");
        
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
                FFprobe ffprobe = new(ffprobePath);
                int result = await ffprobe.GetMediaInfoAsync(items[0].Path);
                bool status = true;
                while(status)
                {
                    if(result == 0)
                    {
                        status = false;
                    }
                }
                MainFrame.Navigate(typeof(Video));
                StatusText.Text = "Status: Ready";
            }
            else if (audioSuffix.Contains(Path.GetExtension(items[0].Path)))
            {
                MainFrame.Navigate(typeof(Audio));
                StatusText.Text = "Status: Ready";
            }
            else
            {
                MainFrame.Navigate(typeof(Error));
                StatusText.Text = "Status: Error ❌";
            }
            PathTextBox.Text = items[0].Path;

        }
    }
}
