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
using System.Text;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Windows.System;
using Windows.UI.WindowManagement;
using WinRT.Interop;
// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace NachoVC.Assets;

/// <summary>
/// An empty page that can be used on its own or navigated to within a Frame.
/// </summary>
/// 

public class VRule
{
    public string fileInputPath { get; set; }
    public string Format { get; set; }
    public string Encoder { get; set; }
    public string CMValue { get; set; }
    public string preset { get; set; }
    public string resolution { get; set; }
    public string frame { get; set; }
    public string fileOutputPath { get; set; }
    public string nb_frames { get; set; }
    public int bitrate { get; set; } // 0.CRF ; 1.CQ ; 2.Mbps
    public bool isNV { get; set; }
}

public sealed partial class Video : Page
{
    public Video()
    {
        InitializeComponent();
        CQRadio.Visibility = Visibility.Collapsed;
        CQMode.Visibility = Visibility.Collapsed;
        MbpsMode.Visibility = Visibility.Collapsed;
        NVPreset.Visibility = Visibility.Collapsed;
        OriginalText.Visibility = Visibility.Collapsed;
        ResolutionButton169.Visibility = Visibility.Collapsed;
        ResolutionButton1610.Visibility = Visibility.Collapsed;
        ResolutionButton43.Visibility = Visibility.Collapsed;
        ResolutionButton916.Visibility = Visibility.Collapsed;
        FPSChange.Visibility = Visibility.Collapsed;

        string id = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "GUID.txt"));
        File.Delete(Path.Combine(AppContext.BaseDirectory, "GUID.txt"));
        ReadVideoInfo(id);
    }

    VRule rule = new();

    public MainWindow MainWin { get; set; }
    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        if (e.Parameter is MainWindow win)
        {
            MainWin = win;
        }
    }

    //读取视频信息
    VideoInfo videoInfo = new();
    AudioInfo audioInfo = new();
    string inputPath;
    string outputPath;
    private void ReadVideoInfo(string id)
    {
        JObject json = JObject.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Assets", "Temp", $"{id}.json")));
        JArray streams = (JArray)json["streams"];

        if (streams is null)
            return;
        foreach (JObject stream in streams)
        {
            string type = (string)stream["codec_type"];

            if (type == "video")
            {
                videoInfo.codec_name = (string)stream["codec_name"];
                videoInfo.width = (string)stream["width"];
                videoInfo.height = (string)stream["height"];
                videoInfo.display_aspect_ratio = (string)stream["display_aspect_ratio"];
                videoInfo.pix_fmt = (string)stream["pix_fmt"];

                string temp = (string)stream["r_frame_rate"];
                string[] parts = temp.Split('/');
                double.TryParse(parts[0], out double part0);
                double.TryParse(parts[1], out double part1);
                videoInfo.r_frame_rate = (part0 / part1).ToString("F2");

                videoInfo.duration = (string)stream["duration"];
                videoInfo.nb_frames = null;
                if(stream.TryGetValue("nb_frames",out JToken token))
                    videoInfo.nb_frames = (string)stream["nb_frames"];

            }
            else if (type == "audio")
            {
                audioInfo.codec_name = (string)stream["codec_name"];
                audioInfo.codec_type = (string)stream["codec_type"];
                audioInfo.sample_rate = (string)stream["sample_rate"];
                audioInfo.channels = (string)stream["channels"];
                audioInfo.channel_layout = (string)stream["channel_layout"];
            }
        }

        //视频信息
        codec_name_videoinfo.Text = videoInfo.codec_name;
        resolution_videoinfo.Text = $"{videoInfo.width}x{videoInfo.height}";
        display_aspect_ratio_videoinfo.Text = videoInfo.display_aspect_ratio;
        pix_fmt_videoinfo.Text = videoInfo.pix_fmt;
        r_frame_rate_videoinfo.Text = videoInfo.r_frame_rate;
        duration_videoinfo.Text = videoInfo.duration;
        if(videoInfo.nb_frames ==null)
            nb_frames.Text = "unknow";
        else
            nb_frames.Text = videoInfo.nb_frames;

        //音频信息
        codec_name_audioinfo.Text = audioInfo.codec_name;
        sample_rate.Text = audioInfo.sample_rate;
        channels_audioinfo.Text = audioInfo.channels;
        channel_layout_audioinfo.Text = audioInfo.channel_layout;

        CoverImage.Source = new BitmapImage(new Uri(Path.Combine(AppContext.BaseDirectory, "Assets", "Temp", $"{id}.jpg")));

        inputPath = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Path.txt"));
        File.Delete(Path.Combine(AppContext.BaseDirectory, "Path.txt"));

        string dir = Path.GetDirectoryName(inputPath);
        string nameNoExt = Path.GetFileNameWithoutExtension(inputPath);
        string ext = FormatButton.Content.ToString();
        outputPath = Path.Combine(dir, $"{nameNoExt}_output{ext}");

        OutputPath.Text = outputPath;
    }
    private void OutputPath_Changed(object sender, TextChangedEventArgs e)
    {
        if (string.IsNullOrEmpty(OutputPath.Text))
            return;
        string noExt = Path.GetFileNameWithoutExtension(OutputPath.Text);
        string dir = Path.GetDirectoryName(OutputPath.Text);
        if (string.IsNullOrEmpty(dir))
            return;
        OutputPath.Text = Path.Combine(dir, noExt + FormatButton.Content.ToString());
        outputPath = OutputPath.Text;
    }
    //切换目标格式的功能
    private void FormatClick(object sender, RoutedEventArgs e)
    {
        if(sender is MenuFlyoutItem item)
        {
            FormatButton.Content = item.Text;
            if((string)FormatButton.Content == ".HEVC")
            {
                libx264.Visibility = Visibility.Collapsed;
                h264_nvenc.Visibility = Visibility.Collapsed;
                EncoderButton_Click(libx265, new RoutedEventArgs());
            }
            else
            {
                libx264.Visibility = Visibility.Visible;
                h264_nvenc.Visibility = Visibility.Visible;
                EncoderButton_Click(libx264, new RoutedEventArgs());
            }
            string dir = Path.GetDirectoryName(outputPath);
            string nameNoExt = Path.GetFileNameWithoutExtension(outputPath);
            string ext = FormatButton.Content.ToString();
            outputPath = Path.Combine(dir, $"{nameNoExt}{ext}");
            OutputPath.Text = outputPath;
        }
    }

    //Mbps滑块相关
    private void MbpsSlider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        double value = e.NewValue;
        if (MbpsValue == null)
            return;
        MbpsValue.Text = value.ToString();
    }
    private void MbpsValueChange(object sender, TextChangedEventArgs e)
    {
        if (double.TryParse(MbpsValue.Text, out double value))
        {
            if(value >= MbpsSlider.Minimum && value <= MbpsSlider.Maximum)
            {
                MbpsSlider.Value = value;
            }
        }
    }

    //切换编码器的功能
    private void EncoderButton_Click(object sender, RoutedEventArgs e)
    {
        if(sender is MenuFlyoutItem value)
        {
            EncoderButton.Content = value.Text;
            if ((string)EncoderButton.Content == "libx264" || (string)EncoderButton.Content == "libx265")
            {
                rule.isNV = false;
                MbpsMode.Visibility = Visibility.Collapsed;
                CQRadio.Visibility = Visibility.Collapsed;
                CRFRadio.Visibility = Visibility.Visible;
                CRFRadio.IsChecked = true;
                CQMode.Visibility = Visibility.Collapsed;
                CRFMode.Visibility = Visibility.Visible;
                NVPreset.Visibility = Visibility.Collapsed;
                CPUPreset.Visibility = Visibility.Visible;
            }
            else if ((string)EncoderButton.Content == "h264_nvenc" || (string)EncoderButton.Content == "hevc_nvenc")
            {
                rule.isNV = true;
                MbpsMode.Visibility = Visibility.Collapsed;
                CRFRadio.Visibility = Visibility.Collapsed;
                CQRadio.Visibility = Visibility.Visible;
                CQRadio.IsChecked = true;
                CRFMode.Visibility = Visibility.Collapsed;
                CQMode.Visibility = Visibility.Visible;
                CRFMode.Visibility = Visibility.Collapsed;
                CPUPreset.Visibility = Visibility.Collapsed;
                NVPreset.Visibility = Visibility.Visible;
            }
            else
            {
                CPUPreset.Visibility = Visibility.Collapsed;
                NVPreset.Visibility = Visibility.Collapsed;
            }
        }

    }

    //CRF和CQ滑块相关
    private void CRFValueChange(object sender, TextChangedEventArgs e)
    {
        if (double.TryParse(CRFValue.Text, out double value))
        {
            if (value >= CRFSlider.Minimum && value <= CRFSlider.Maximum)
            {
                CRFSlider.Value = value;
            }
        }
    }
    private void CRFSlider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        double value = e.NewValue;
        if (CRFValue == null)
            return;
        CRFValue.Text = value.ToString();
    }
    private void CQValueChange(object sender, TextChangedEventArgs e)
    {
        if (double.TryParse(CQValue.Text, out double value))
        {
            if (value >= CQSlider.Minimum && value <= CQSlider.Maximum)
            {
                CQSlider.Value = value;
            }
        }
    }
    private void CQSlider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        double value = e.NewValue;
        if (CQValue == null)
            return;
        CQValue.Text = value.ToString();
    }
    

    //CRF和Mbps功能切换方法
    private void CRFMode_Click(object sender, RoutedEventArgs e)
    {
        rule.bitrate = 0;
        MbpsMode.Visibility = Visibility.Collapsed;
        CQMode.Visibility = Visibility.Collapsed;
        CRFMode.Visibility = Visibility.Visible;
    }
    private void CQMode_Click(object sender, RoutedEventArgs e)
    {
        rule.bitrate = 1;
        CRFMode.Visibility = Visibility.Collapsed;
        MbpsMode.Visibility = Visibility.Collapsed;
        CQMode.Visibility = Visibility.Visible;
    }
    private void MbpsMode_Click(object sender, RoutedEventArgs e)
    {
        rule.bitrate = 2;
        CQMode.Visibility = Visibility.Collapsed;
        CRFMode.Visibility = Visibility.Collapsed;
        MbpsMode.Visibility = Visibility.Visible;
    }

    //preset切换方法
    private void PresetButton_Click(object sender, RoutedEventArgs e)
    {
        if(sender is MenuFlyoutItem value)
        {
            PresetButton.Content = value.Text;
        }
    }
    private void NVPresetButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem value)
        {
            NVPresetButton.Content = value.Text;
        }
    }

    //分辨率缩放
    private void KeepOriginal_Checked(object sender, RoutedEventArgs e)
    {
        if (ResolutionButton43 is null || ResolutionButton1610 is null || ResolutionButton169 is null|| ResolutionButton916 is null || FPSChange is null)
            return;
        OriginalText.Visibility = Visibility.Collapsed;
        ResolutionButton43.Visibility = Visibility.Collapsed;
        ResolutionButton169.Visibility = Visibility.Collapsed;
        ResolutionButton1610.Visibility = Visibility.Collapsed;
        ResolutionButton916.Visibility = Visibility.Collapsed;
        FPSChange.Visibility = Visibility.Collapsed;
    }
    private void KeepOriginal_UnChecked(object sender, RoutedEventArgs e)
    {
        if (ResolutionButton43 is null ||ResolutionButton1610 is null||ResolutionButton169 is null || ResolutionButton916 is null || FPSChange is null)
            return;
        OriginalText.Visibility= Visibility.Visible;

        if (videoInfo.display_aspect_ratio == "16:9")
            ResolutionButton169.Visibility = Visibility.Visible;
        if(videoInfo.display_aspect_ratio == "4:3")
            ResolutionButton43.Visibility = Visibility.Visible;
        if (videoInfo.display_aspect_ratio == "16:10")
            ResolutionButton1610.Visibility = Visibility.Visible;
        if(videoInfo.display_aspect_ratio == "9:16")
            ResolutionButton916.Visibility = Visibility.Visible;

        FPSChange.Visibility = Visibility.Visible;
    }
    private void ResolutionButton169_Click(object sender, RoutedEventArgs e)
    {
        if(sender is MenuFlyoutItem value)
        {
            ResolutionButton169.Content = value.Text;
        }
    }
    private void ResolutionButton1610_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem value)
        {
            ResolutionButton1610.Content = value.Text;
        }
    }
    private void ResolutionButton43_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem value)
        {
            ResolutionButton43.Content = value.Text;
        }
    }
    private void ResolutionButton916_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem value)
        {
            ResolutionButton916.Content = value.Text;
        }
    }
    //FPS修改
    private void FPSButton_Click(object sender, RoutedEventArgs e)
    {
        if(sender is MenuFlyoutItem value)
        {
            FPSButton.Content = value.Text;
        }
    }
    //浏览路径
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
            string dir = folder.Path;
            string noExt = Path.GetFileNameWithoutExtension(OutputPath.Text);
            OutputPath.Text = Path.Combine(dir, noExt + FormatButton.Content.ToString());
        }
        else
        {
            return;
        }
    }

    public void ReturnValue(bool status)
    {
        if(status == true)
        {
            MainWin.StatusBar.Background = new SolidColorBrush(ColorHelper.FromArgb(255, 0x14, 0x14, 0x14));
            MainWin.RootBorder.BorderBrush = new SolidColorBrush(ColorHelper.FromArgb(255, 0x14, 0x14, 0x14));
            MainWin.StatusText.Text = "Status: Ready";
            RunButton.Visibility = Visibility.Visible;
        }
    }

    //开始按钮
    private void RunButton_Click(object sender, RoutedEventArgs e)
    {
        
        rule.fileInputPath = inputPath;
        rule.Format = FormatButton.Content.ToString();
        rule.Encoder = EncoderButton.Content.ToString();
        rule.nb_frames = nb_frames.Text;
        if (rule.bitrate == 0) {
            rule.CMValue = CRFSlider.Value.ToString();
        }
        else if (rule.bitrate == 1)
        {
            rule.CMValue = CQSlider.Value.ToString();
        }
        else if (rule.bitrate == 2){
            rule.CMValue = MbpsSlider.Value.ToString();
        }

        if(EncoderButton.Content.ToString() == "libx264" || EncoderButton.Content.ToString() == "libx265")
        {
            rule.preset = PresetButton.Content.ToString();
        }
        else if(EncoderButton.Content.ToString() == "h264_nvenc" || EncoderButton.Content.ToString() == "hevc_nvenc")
        {
            rule.preset = NVPresetButton.Content.ToString();
        }

        if(KeepOriginal.IsChecked == true)
        {
            rule.resolution = "null";
            rule.frame = "null";
        }
        else
        {
            if(videoInfo.display_aspect_ratio == "16:9")
            {
                if(ResolutionButton169.Content.ToString() == "保持原画")
                {
                    rule.resolution = "null";
                }
                else
                {
                    string temp = ResolutionButton169.Content.ToString();
                    switch(temp)
                    {
                        case "8K":
                            rule.resolution = "7680:4320";
                            break;
                        case "4K":
                            rule.resolution = "3840:2160";
                            break;
                        case "2K":
                            rule.resolution = "2560:1440";
                            break;
                        case "1080p":
                            rule.resolution = "1920:1080";
                            break;
                        case "720p":
                            rule.resolution = "1280:720";
                            break;
                        case "480p":
                            rule.resolution = "854:480";
                            break;
                    }
                }
            }
            if (videoInfo.display_aspect_ratio == "9:16")
            {
                if (ResolutionButton916.Content.ToString() == "保持原画")
                {
                    rule.resolution = "null";
                }
                else
                {
                    string temp = ResolutionButton916.Content.ToString();
                    switch (temp)
                    {
                        case "8K":
                            rule.resolution = "4320:7680";
                            break;
                        case "4K":
                            rule.resolution = "2160:3840";
                            break;
                        case "2K":
                            rule.resolution = "1440:2560";
                            break;
                        case "1080p":
                            rule.resolution = "1080:1920";
                            break;
                        case "720p":
                            rule.resolution = "720:1280";
                            break;
                        case "480p":
                            rule.resolution = "480:854";
                            break;
                    }
                }
            }
            if (videoInfo.display_aspect_ratio == "4:3")
            {
                if (ResolutionButton43.Content.ToString() == "保持原画")
                {
                    rule.resolution = "null";
                }
                else
                {
                    string str = ResolutionButton43.Content.ToString();
                    rule.resolution = str.Replace("x", ":");
                }
            }
            if (videoInfo.display_aspect_ratio == "16:10")
            {
                if (ResolutionButton1610.Content.ToString() == "保持原画")
                {
                    rule.resolution = "null";
                }
                else
                {
                    string str = ResolutionButton1610.Content.ToString();
                    rule.resolution = str.Replace("x", ":");
                }
            }
            if((string)FPSButton.Content == "保持原帧率")
            {
                rule.frame = "null";
            }
            else
            {
                string str = FPSButton.Content.ToString();
                rule.frame = str.Replace("FPS", "");
            }
        }

        rule.fileOutputPath = outputPath;

        //输出信息为json
        string json = JsonConvert.SerializeObject(rule, Formatting.Indented);
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "VideoCFG.json"), json);

        MainWin.StatusBar.Background = new SolidColorBrush(ColorHelper.FromArgb(255, 0x7A, 0x21, 0x01));
        MainWin.RootBorder.BorderBrush = new SolidColorBrush(ColorHelper.FromArgb(255, 0x7A, 0x21, 0x01));
        MainWin.StatusText.Text = "Status: Running...";
        RunButton.Visibility = Visibility.Collapsed;
        Start startWindow = new(this);
        startWindow.Activate();
    }

    
}
