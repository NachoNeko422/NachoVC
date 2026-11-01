using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NachoVC.Assets
{
    public class AudioInfo
    {
        public string codec_name { get; set; }//编码器名称
        public string codec_type { get; set; }//轨道类型
        public string sample_rate { get; set; }//采样率
        public string channels { get; set; }//声道数
        public string channel_layout { get; set; }//声道布局
    }
}
