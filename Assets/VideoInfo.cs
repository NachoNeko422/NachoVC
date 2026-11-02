using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NachoVC.Assets
{
    public class VideoInfo
    {
        public string codec_name { get; set; }//编码器名称
        public string codec_type { get; set; }//轨道类型
        public string width { get; set; }
        public string height { get; set; }
        public string display_aspect_ratio { get; set; }//视频比例
        public string pix_fmt { get; set; }//颜色格式
        public string r_frame_rate { get; set; }//帧率
        public string duration { get; set; }//时长
        public string nb_frames { get; set; }//总帧数
    }
}
