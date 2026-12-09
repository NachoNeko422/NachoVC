using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.Windows.Storage.Pickers;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text.Json;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Windows.Globalization;
using Windows.Storage.Provider;
using Windows.UI.ViewManagement;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace NachoVC.Assets
{
    /// <summary>
    /// An empty page that can be used on its own or navigated to within a Frame.
    /// </summary>
    /// 
    class MkvInfo
    {
        public string date_local; //创建时间
        public string title;
        public string file_name;
        public string muxing_application; //压制工具
    }

    public sealed partial class MultiTrack : Page
    {

        public MultiTrack()
        {
            InitializeComponent();       
        }
        string filePath;
        string GUID;
        List<NachoStream> AllStreams = new();
        string outputPath;
        MkvInfo mkvInfo = new();
        MainWindow MainWin;
        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            if (e.Parameter is (MainWindow win,string guid, string path))
            {
                GUID = guid;
                filePath = path;
                MainWin = win;
                GetStreamsInfo();
                ReadVideoInfo();
                ForeachStreams();
                OutputPath.Text = Path.GetDirectoryName(path);
                outputPath = OutputPath.Text;
            }
        }
        private void GetStreamsInfo()
        {
            //获取轨道信息
            JObject streamsJson = JObject.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Assets", "Temp", $"{GUID}MultiTrackInfo.json")));
            JObject Ffmpegjson = JObject.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Assets", "Temp", $"{GUID}.json")));
            JArray tracks = (JArray)streamsJson["tracks"]!;
            JArray streams = (JArray)Ffmpegjson["streams"]!;
            mkvInfo.date_local = (string)streamsJson["container"]?["properties"]?["date_local"];
            mkvInfo.title = (string)streamsJson["container"]?["properties"]?["title"];
            mkvInfo.muxing_application = (string)streamsJson["container"]?["properties"]?["muxing_application"];
            mkvInfo.file_name = (string)streamsJson["file_name"];

            for (int i =0;i<tracks.Count;i++)
            {
                NachoStream stream = new();
                
                stream.title = mkvInfo.title;
                stream.file_name = mkvInfo.file_name;
                stream.index = (int)tracks[i]["id"];
                stream.codec_name = (string)tracks[i]["codec"];
                stream.codec_type = (string)tracks[i]["type"];
                stream.codec_id = (string)tracks[i]["properties"]?["codec_id"];
                stream.language = (string)tracks[i]["properties"]?["language"];
                stream.track_name = (string)tracks[i]["properties"]?["track_name"];
                stream.display_dimensions = (string)tracks[i]["properties"]?["display_dimensions"];
                stream.display_aspect_ratio = (string)streams[i]["display_aspect_ratio"];
                stream.pix_fmt = (string)streams[i]["pix_fmt"];
                

                string temp = (string)streams[i]["r_frame_rate"];
                string[] parts = temp.Split('/');
                double.TryParse(parts[0], out double part0);
                double.TryParse(parts[1], out double part1);
                stream.r_frame_rate = (part0 / part1).ToString("F2");

                stream.duration = (string)tracks[i]["properties"]?["tag_duration"];
                stream.nb_frames = (string)tracks[i]["properties"]?["tag_number_of_frames"];
                stream.sample_rate = (string)streams[i]["sample_rate"];
                stream.channels = (string)streams[i]["channels"];
                stream.channel_layout = (string)streams[i]["channel_layout"];

                AllStreams.Add(stream);
            }
        }
        
        private void ReadVideoInfo()
        {
            for(int i =0;i < AllStreams.Count;i++)
            {
                if (AllStreams[i].codec_type == "video")
                {
                    //视频信息
                    codec_name_videoinfo.Text = AllStreams[i].codec_name.Split('/')[0];
                    resolution_videoinfo.Text = AllStreams[i].display_dimensions;
                    display_aspect_ratio_videoinfo.Text = AllStreams[i].display_aspect_ratio;
                    r_frame_rate_videoinfo.Text = AllStreams[i].r_frame_rate;
                    duration_videoinfo.Text = AllStreams[i].duration.Split('.')[0];
                    string pix = AllStreams[i].pix_fmt;
                    if (pix.Contains("10"))
                    {
                        pix_fmt_videoinfo.Text = "10 bit";
                    }
                    else if (pix.Contains("12"))
                    {
                        pix_fmt_videoinfo.Text = "12 bit";
                    }
                    else if (pix.Contains("16"))
                    {
                        pix_fmt_videoinfo.Text = "16 bit";
                    }
                    else
                    {
                        pix_fmt_videoinfo.Text = "8 bit";
                    }

                    if (AllStreams[i].nb_frames == null)
                        nb_frames.Text = "unknow";
                    else
                        nb_frames.Text = AllStreams[i].nb_frames;

                    break;
                }
            }
            for(int i =0; i< AllStreams.Count;i++)
            {
                if (AllStreams[i].codec_type == "audio")
                {
                    //音频信息
                    codec_name_audioinfo.Text = AllStreams[i].codec_name;
                    sample_rate.Text = AllStreams[i].sample_rate;
                    channels_audioinfo.Text = AllStreams[i].channels;
                    channel_layout_audioinfo.Text = AllStreams[i].channel_layout;
                }
            }

            //视频封面
            CoverImage.Source = new BitmapImage(new Uri(Path.Combine(AppContext.BaseDirectory, "Assets", "Temp", $"{GUID}.jpg")));

            //左下信息区域
            TextBlock infoBlock = new()
            {
                Text = $"创建时间: {mkvInfo.date_local}\n标题: {mkvInfo.title}\n压制工具: {mkvInfo.muxing_application}"
            };
            MkvInfoPanel.Children.Add(infoBlock);

        }
        private void ForeachStreams()
        {
            int count = 1;
            foreach(NachoStream stream in AllStreams)
            {
                switch (stream.codec_type)
                {
                    case "video":
                        {
                            CheckBox checkBox = new CheckBox
                            {
                                Content = $"Track {count} [video][{stream.codec_name}][{stream.track_name}][{stream.language}][{stream.display_dimensions}]",
                                IsChecked = true
                            };
                            VideoStreamsPanel.Children.Add(checkBox);
                            count++;
                            continue;
                        }
                    case "audio":
                        {
                            CheckBox checkBox = new CheckBox
                            {
                                Content = $"Track {count} [audio][{stream.codec_name}][{stream.track_name}][{stream.language}][{stream.display_dimensions}]",
                                IsChecked = true
                            };
                            VideoStreamsPanel.Children.Add(checkBox);
                            count++;
                            continue;
                        }
                        
                    case "subtitles":
                        {
                            CheckBox checkBox = new CheckBox
                            {
                                Content = $"Track {count} [subtitle][{stream.codec_name}][{stream.track_name}][{stream.language}]",
                                IsChecked = true
                            };
                            VideoStreamsPanel.Children.Add(checkBox);
                            count++;
                            continue;
                        }
                }
                
            }
        }
        
        public void ReturnValue(bool status)
        {
            if (status == true)
            {
                MainWin.StatusBar.Background = new SolidColorBrush(ColorHelper.FromArgb(255, 0x14, 0x14, 0x14));
                MainWin.RootBorder.BorderBrush = new SolidColorBrush(ColorHelper.FromArgb(255, 0x14, 0x14, 0x14));
                MainWin.StatusText.Text = "Status: Ready";
                RunButton.Visibility = Visibility.Visible;
            }
        }
        private void RunButton_Click(object sender, RoutedEventArgs e)
        {
            int countChecked = 0;
            for (int i = 0; i < AllStreams.Count; i++)
            {
                CheckBox checkBox = (CheckBox)VideoStreamsPanel.Children[i];
                if (checkBox.IsChecked == true)
                {
                    AllStreams[i].isChecked = true;
                    countChecked++;
                }
                else
                {
                    AllStreams[i].isChecked = false;
                }
            }
            if(countChecked != 0)
            {
                //start逻辑
                MainWin.StatusBar.Background = new SolidColorBrush(ColorHelper.FromArgb(255, 0x7A, 0x21, 0x01));
                MainWin.RootBorder.BorderBrush = new SolidColorBrush(ColorHelper.FromArgb(255, 0x7A, 0x21, 0x01));
                MainWin.StatusText.Text = "Status: Running...";
                RunButton.Visibility = Visibility.Collapsed;
                Start startWindow = new(this, filePath, outputPath, AllStreams);
                startWindow.Activate();
            }
        }

        private async void PathButton_Click(object sender, RoutedEventArgs e)
        {
            var windowId = XamlRoot.ContentIslandEnvironment.AppWindowId;
            var folderPicker = new FolderPicker(windowId)
            {
                CommitButtonText = "选择输出文件夹"
            };

            var folder = await folderPicker.PickSingleFolderAsync();
            if (folder != null)
            {
                outputPath = folder.Path;
                OutputPath.Text = outputPath;
            }
            else
            {
                return;
            }
        }
    }
}
