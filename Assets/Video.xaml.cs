using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using System.Threading.Tasks;
using System.Text.Json.Nodes;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Microsoft.UI.Xaml.Media.Imaging;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace NachoVC.Assets;

/// <summary>
/// An empty page that can be used on its own or navigated to within a Frame.
/// </summary>
public sealed partial class Video : Page
{
    public Video()
    {
        InitializeComponent();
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

    //读取视频信息
    VideoInfo videoInfo = new();
    AudioInfo audioInfo = new();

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
                videoInfo.r_frame_rate = (string)stream["r_frame_rate"];
                videoInfo.duration = (string)stream["duration"];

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

        //音频信息
        codec_name_audioinfo.Text = audioInfo.codec_name;
        sample_rate.Text = audioInfo.sample_rate;
        channels_audioinfo.Text = audioInfo.channels;
        channel_layout_audioinfo.Text = audioInfo.channel_layout;

        CoverImage.Source = new BitmapImage(new Uri(Path.Combine(AppContext.BaseDirectory, "Assets", "Temp", $"{id}.jpg")));
    }

    //切换目标格式的功能
    private void FormatClick(object sender, RoutedEventArgs e)
    {
        if(sender is MenuFlyoutItem item)
        {
            FormatButton.Content = item.Text;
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
                NVPreset.Visibility = Visibility.Collapsed;
                CPUPreset.Visibility = Visibility.Visible;
            }
            else if ((string)EncoderButton.Content == "h264_nvenc" || (string)EncoderButton.Content == "hevc_nvenc")
            {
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

    //CRF滑块相关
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

    //CRF和Mbps功能切换方法
    private void CRFMode_Click(object sender, RoutedEventArgs e)
    {
        MbpsMode.Visibility = Visibility.Collapsed;
        CRFMode.Visibility = Visibility.Visible;
    }
    private void MbpsMode_Click(object sender, RoutedEventArgs e)
    {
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

    //分辨率缩放(应在读取视频信息功能完善后改一下这里，现在总是4:3)
    private void KeepOriginal_Checked(object sender, RoutedEventArgs e)
    {
        if (ResolutionButton43 is null || FPSChange is null)
            return;
        OriginalText.Visibility = Visibility.Collapsed;
        ResolutionButton43.Visibility = Visibility.Collapsed;
        FPSChange.Visibility = Visibility.Collapsed;
    }
    private void KeepOriginal_UnChecked(object sender, RoutedEventArgs e)
    {
        if (ResolutionButton43 is null || FPSChange is null)
            return;
        OriginalText.Visibility= Visibility.Visible;
        ResolutionButton43.Visibility = Visibility.Visible;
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
}
