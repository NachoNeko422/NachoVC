using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NachoVC.Assets
{
    public class NachoStream
    {
        public bool isChecked = true;
        public int index;
        public string codec_name;//编码器名称
        public string codec_type;//轨道类型
        public string language;
        public string track_name;
        public string title;
        public string codec_id;
        public string file_name;

        //Video
        public string width { get; set; }
        public string height { get; set; }
        public string display_dimensions { get; set; }
        public string display_aspect_ratio { get; set; }//视频比例
        public string pix_fmt { get; set; }//颜色格式
        public string r_frame_rate { get; set; }//帧率
        public string duration { get; set; }//时长
        public string nb_frames { get; set; }//总帧数

        //Audio
        public string sample_rate { get; set; }//采样率
        public string channels { get; set; }//声道数
        public string channel_layout { get; set; }//声道布局
    }
}
