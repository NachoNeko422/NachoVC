using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Unicode;
using System.Threading.Tasks;

namespace NachoVC
{
    public class NachoConvert
    {
        private readonly string _ffprobePath;
        private readonly string _ffmpegPath;
        private readonly string _mkvmergePath;
        private readonly string GUID;

        public NachoConvert(string FPath,string MPath, string GUID)
        {
            _ffprobePath = System.IO.Path.Combine(FPath, "ffprobe.exe");
            _ffmpegPath = System.IO.Path.Combine(FPath, "ffmpeg.exe");
            _mkvmergePath = System.IO.Path.Combine(MPath, "mkvmerge.exe");
            this.GUID = GUID;
        }

        private async Task<int> RunProcessAsync(ProcessStartInfo psi)
        {
            using Process process = new()
            {
                StartInfo = psi
            };

            process.Start();

            // 同时读取两个输出流，避免缓冲区堵塞
            Task<string> outputTask = process.StandardOutput.ReadToEndAsync();

            Task<string> errorTask = process.StandardError.ReadToEndAsync();

            await process.WaitForExitAsync();

            string output = await outputTask;
            string error = await errorTask;

            return process.ExitCode == 0 ? 0 : 1;
        }

        // 获取视频信息
        public async Task<int> GetMediaInfoAsync(string filePath)
        {
            string outputPath = System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "Temp", $"{GUID}.json");

            ProcessStartInfo psi = new()
            {
                FileName = _ffprobePath,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            psi.ArgumentList.Add("-v");
            psi.ArgumentList.Add("quiet");
            psi.ArgumentList.Add("-print_format");
            psi.ArgumentList.Add("json");
            psi.ArgumentList.Add("-show_format");
            psi.ArgumentList.Add("-show_streams");
            psi.ArgumentList.Add("-o");
            psi.ArgumentList.Add(outputPath);
            psi.ArgumentList.Add(filePath);

            return await RunProcessAsync(psi);
        }

        // 获取第三秒缩略图
        public async Task<int> GetThumbnailAsync(string filePath,string hasAVC,string rFrameRateStr)
        {

            string outputPath = System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "Temp", $"{GUID}.jpg");

            ProcessStartInfo psi = new()
            {
                FileName = _ffmpegPath,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            
            if (hasAVC == "false")
            {
                var frParts = rFrameRateStr.Split('/');
                double inputFps = Convert.ToDouble(frParts[0]) / Convert.ToDouble(frParts[1]);

                psi.ArgumentList.Add("-r");
                psi.ArgumentList.Add(inputFps.ToString("0.000"));
                psi.ArgumentList.Add("-i");
                psi.ArgumentList.Add(filePath);
                psi.ArgumentList.Add("-ss");
                psi.ArgumentList.Add("2");
                psi.ArgumentList.Add("-frames:v");
                psi.ArgumentList.Add("1");
                psi.ArgumentList.Add("-q:v");
                psi.ArgumentList.Add("2");
                psi.ArgumentList.Add("-y");
                psi.ArgumentList.Add(outputPath);
            }
            else
            {
                psi.ArgumentList.Add("-ss");
                psi.ArgumentList.Add("3");
                psi.ArgumentList.Add("-i");
                psi.ArgumentList.Add(filePath);
                psi.ArgumentList.Add("-frames:v");
                psi.ArgumentList.Add("1");
                psi.ArgumentList.Add("-q:v");
                psi.ArgumentList.Add("2");
                psi.ArgumentList.Add("-y");
                psi.ArgumentList.Add(outputPath);
            }

            return await RunProcessAsync(psi);
        }

        //判断轨道数量
        public async Task<int> GetStreamsCount(string filePath)
        {
            string outputPath = System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "Temp", $"{GUID}Info.json");

            ProcessStartInfo psi = new()
            {
                FileName = _ffprobePath,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            psi.ArgumentList.Add("-v");
            psi.ArgumentList.Add("error");
            psi.ArgumentList.Add("-show_entries");
            psi.ArgumentList.Add("stream=index,codec_type,codec_name:stream_tags=language,title");
            psi.ArgumentList.Add("-of");
            psi.ArgumentList.Add("json");
            psi.ArgumentList.Add("-o");
            psi.ArgumentList.Add(outputPath);
            psi.ArgumentList.Add(filePath);

            return await RunProcessAsync(psi);
        }

        //利用MkvTool获取视频信息
        public async Task<int> GetMultiTrackInfoAsync(string filePath)
        {
            string outputPath = System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "Temp", $"{GUID}MultiTrackInfo.json");

            ProcessStartInfo psi = new()
            {
                FileName = _mkvmergePath,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };

            psi.ArgumentList.Add("-J");
            psi.ArgumentList.Add(filePath);

            using Process process = new()
            {
                StartInfo = psi
            };

            process.Start();

            Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
            Task<string> errorTask = process.StandardError.ReadToEndAsync();

            await process.WaitForExitAsync();

            string output = await outputTask;
            string error = await errorTask;

            if (process.ExitCode != 0)
            {
                return 1;
            }

            await System.IO.File.WriteAllTextAsync(outputPath, output,new UTF8Encoding(false));
            return 0;
        }
    }
}
