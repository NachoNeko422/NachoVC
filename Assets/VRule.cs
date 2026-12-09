using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NachoVC.Assets
{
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
        public bool isRaw { get; set; }
        public string RawFixFPS { get; set; }
    }
}
