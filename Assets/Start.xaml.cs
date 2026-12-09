using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.UI.Xaml.Shapes;
using Microsoft.Windows.AppLifecycle;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.Foundation.Collections;
using WinRT.Interop;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace NachoVC.Assets
{
    /// <summary>
    /// An empty window that can be used on its own or navigated to within a Frame.
    /// </summary>
    /// 

    public sealed partial class Start : Window
    {
        private Video _mainPage = null;
        private MultiTrack _mutiPage = null;

        public Start(Video page)
        {
            AppWindow.Resize(new Windows.Graphics.SizeInt32(900, 500));
            var presenter = AppWindow.Presenter as OverlappedPresenter;
            ExtendsContentIntoTitleBar = true;
            if (presenter != null)
            {
                presenter.IsResizable = false;
                presenter.IsMaximizable = false;
            }
            InitializeComponent();

            IntPtr hwnd = WindowNative.GetWindowHandle(this);
            WindowId windowId = Win32Interop.GetWindowIdFromWindow(hwnd);
            AppWindow appWindow = AppWindow.GetFromWindowId(windowId);
            appWindow.Closing += AppWindow_Closing;

            _mainPage = page;

            rule = JsonConvert.DeserializeObject<VRule>(File.ReadAllText(System.IO.Path.Combine(AppContext.BaseDirectory, "VideoCFG.json")));
            File.Delete(System.IO.Path.Combine(AppContext.BaseDirectory, "VideoCFG.json"));
            if(rule.nb_frames != "unknow")
            {
                ProgressBarUI.IsIndeterminate = false;
                ProgressBarUI.Minimum = 0;
                double.TryParse(rule.nb_frames, out double max);
                ProgressBarUI.Maximum = max;
            }
            else
            {
                ProgressBarUI.IsIndeterminate = true;
            }
            
            RootGrid.Loaded += async (_, _) =>
            {
                runTask = StartRun();
                result = await runTask;

                if (result == 0)
                {
                    _mainPage.ReturnValue(true);
                    Close();
                }
            };
        }
        public Start(MultiTrack page, string mkvPathM,string outPath,List<NachoStream> streams)
        {
            AppWindow.Resize(new Windows.Graphics.SizeInt32(900, 500));
            var presenter = AppWindow.Presenter as OverlappedPresenter;
            ExtendsContentIntoTitleBar = true;
            if (presenter != null)
            {
                presenter.IsResizable = false;
                presenter.IsMaximizable = false;
            }
            InitializeComponent();

            TimeUIPanel.Visibility = Visibility.Collapsed;
            SpeedUIPanel.Visibility = Visibility.Collapsed;
            FrameUIPanel.Visibility = Visibility.Collapsed;

            IntPtr hwnd = WindowNative.GetWindowHandle(this);
            WindowId windowId = Win32Interop.GetWindowIdFromWindow(hwnd);
            AppWindow appWindow = AppWindow.GetFromWindowId(windowId);
            appWindow.Closing += AppWindow_Closing;

            _mutiPage = page;

            ProgressBarUI.IsIndeterminate = false;
            ProgressBarUI.Minimum = 0;
            ProgressBarUI.Maximum = 100;

            RootGrid.Loaded += async (_, _) =>
            {
                runTask = ExtractMkvAsync(mkvPathM,outPath,streams);
                result = await runTask;

                if (result == 0)
                {
                    _mutiPage.ReturnValue(true);
                    Close();
                }
            };
        }

        int result;
        public VRule rule;
        public string ffmpegPath = System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "ffmpeg", "bin", "ffmpeg.exe");
        public string MkvPath = System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "mkvtoolnix", "mkvextract.exe");
        public string Frame { get; private set; } = "0";
        public string Speed { get; private set; } = "0x";
        public string OutTime { get; private set; } = "00:00:00";

        private Process process;
        private Task<int> runTask;
        private async Task<int> RunProcessAsync(ProcessStartInfo psi)
        {
            using(process = new Process())
            {
                process.StartInfo = psi;
                process.Start();

                // 读取 FFmpeg 完整日志
                Task logTask = Task.Run(async () =>
                {
                    StringBuilder logs = new();
                    StringBuilder current = new();
                    string status = "";
                    char[] buffer = new char[1];
                    bool pendingCR = false;

                    void UpdateUI()
                    {
                        string text = logs.ToString() + status;

                        DispatcherQueue.TryEnqueue(() =>
                        {
                            resultText.Text = text;

                            LogScrollViewer.UpdateLayout();
                            LogScrollViewer.ChangeView(null, LogScrollViewer.ScrollableHeight, null);
                        });
                    }

                    while (await process.StandardError.ReadAsync(buffer, 0, 1) > 0)
                    {
                        char c = buffer[0];

                        if (pendingCR)
                        {
                            if (c == '\n')
                            {
                                logs.AppendLine(current.ToString());
                                current.Clear();
                                pendingCR = false;
                                UpdateUI();
                                continue;
                            }

                            // 单独的 \r：更新动态状态行
                            status = current.ToString();
                            current.Clear();
                            pendingCR = false;
                            UpdateUI();
                        }

                        if (c == '\r')
                        {
                            pendingCR = true;
                        }
                        else if (c == '\n')
                        {
                            logs.AppendLine(current.ToString());
                            current.Clear();
                            UpdateUI();
                        }
                        else
                        {
                            current.Append(c);
                        }
                    }

                    if (current.Length > 0)
                    {
                        status = current.ToString();
                        UpdateUI();
                    }
                });

                // 读取 FFmpeg 进度
                Task progressTask = Task.Run(async () =>
                {
                    while (await process.StandardOutput.ReadLineAsync() is { } line)
                    {
                        DispatcherQueue.TryEnqueue(() =>
                        {
                            if (line.StartsWith("frame="))
                            {
                                if (ProgressBarUI.IsIndeterminate == true)
                                {
                                    FrameUI.Text = line["frame=".Length..] + $"/unknow";
                                }
                                else
                                {
                                    FrameUI.Text = line["frame=".Length..] + $"/{rule.nb_frames}";
                                    double.TryParse(line["frame=".Length..], out double sum);
                                    ProgressBarUI.Value = sum;
                                }
                            }

                            else if (line.StartsWith("speed="))
                                SpeedUI.Text = line["speed=".Length..];

                            else if (line.StartsWith("out_time="))
                                TimeUI.Text = line["out_time=".Length..];
                        });
                    }
                });

                await process.WaitForExitAsync();

                await Task.WhenAll(logTask, progressTask);

                return process.ExitCode == 0 ? 0 : 1;
            }
        }
        private async Task ReadMkvOutputAsync(StreamReader reader,string outputType)
        {
            while (await reader.ReadLineAsync() is string line)
            {
                string currentLine = line;

                Match progressMatch = Regex.Match(currentLine,@"(?:进度|Progress)\s*[:：]\s*(\d+(?:\.\d+)?)\s*%",RegexOptions.IgnoreCase);

                double? progress = null;

                if (progressMatch.Success &&double.TryParse(progressMatch.Groups[1].Value,NumberStyles.Float,CultureInfo.InvariantCulture,out double value))
                {
                    progress = value;
                }

                DispatcherQueue.TryEnqueue(() =>
                {
                    // 将 mkvextract 输出追加到日志框
                    if (string.IsNullOrEmpty(resultText.Text))
                    {
                        resultText.Text = currentLine;
                    }
                    else
                    {
                        resultText.Text += Environment.NewLine + currentLine;
                    }

                    // 更新进度
                    if (progress.HasValue)
                    {
                        ProgressBarUI.Value = progress.Value;
                    }

                    // 自动滚动到底部
                    LogScrollViewer.UpdateLayout();
                    LogScrollViewer.ChangeView(null,LogScrollViewer.ScrollableHeight,null);
                });
            }
        }

        // 开始转换
        public async Task<int> StartRun()
        {
            ProcessStartInfo psi = new()
            {
                FileName = ffmpegPath,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            psi.ArgumentList.Add("-y");

            if (rule.frame == "null")
            {
                if (rule.isRaw == true)
                {
                    psi.ArgumentList.Add("-fflags");
                    psi.ArgumentList.Add("+genpts");
                    psi.ArgumentList.Add("-r");
                    psi.ArgumentList.Add($"{rule.RawFixFPS}");
                }
            }

            psi.ArgumentList.Add("-i");
            psi.ArgumentList.Add(rule.fileInputPath);

            if(rule.resolution != "null")
            {
                psi.ArgumentList.Add("-vf");
                psi.ArgumentList.Add($"scale={rule.resolution}");
            }

            
            if(rule.frame != "null")
            {
                psi.ArgumentList.Add("-r");
                psi.ArgumentList.Add($"{rule.frame}");
            }

            psi.ArgumentList.Add("-c:v");
            psi.ArgumentList.Add(rule.Encoder);

            if(rule.isNV == true)
            {
                psi.ArgumentList.Add("-rc");
                psi.ArgumentList.Add("vbr"); //要提供vbr等模式
            }
            
            if(rule.bitrate == 0)
            {
                psi.ArgumentList.Add("-crf");
                psi.ArgumentList.Add(rule.CMValue);
            }
            else if (rule.bitrate == 1)
            {
                psi.ArgumentList.Add("-cq");
                psi.ArgumentList.Add($"{rule.CMValue}");
            }
            else if(rule.bitrate == 2)
            {
                psi.ArgumentList.Add("-b:v");
                psi.ArgumentList.Add($"{rule.CMValue}M");
            }

            psi.ArgumentList.Add("-progress");
            psi.ArgumentList.Add("pipe:1");

            psi.ArgumentList.Add("-stats_period");
            psi.ArgumentList.Add("0.5");

            psi.ArgumentList.Add(rule.fileOutputPath);

            return await RunProcessAsync(psi);
        }
        public string GetExtension(NachoStream track)
        {
            return track.codec_id switch
            {
                "V_MPEGH/ISO/HEVC" => ".h265",
                "V_MPEG4/ISO/AVC" => ".h264",
                "V_AV1" => ".av1",
                "V_MPEG1" => ".m1v",
                "V_MPEG2" => ".m2v",
                "V_MPEG4/ISO/SP" => ".m4v",
                "V_MPEG4/ISO/ASP" => ".m4v",
                "V_VP8" => ".ivf",
                "V_VP9" => ".ivf",
                "V_THEORA" => ".ogv",

                "A_AAC" => ".aac",
                "A_AAC/MPEG2/MAIN" => ".aac",
                "A_AAC/MPEG2/LC" => ".aac",
                "A_AAC/MPEG2/SSR" => ".aac",
                "A_AAC/MPEG4/MAIN" => ".aac",
                "A_AAC/MPEG4/LC" => ".aac",
                "A_AAC/MPEG4/SSR" => ".aac",
                "A_AAC/MPEG4/LTP" => ".aac",
                "A_FLAC" => ".flac",
                "A_OPUS" => ".opus",
                "A_MPEG/L3" => ".mp3",
                "A_MPEG/L2" => ".mp2",
                "A_AC3" => ".ac3",
                "A_EAC3" => ".eac3",
                "A_DTS" => ".dts",
                "A_TRUEHD" => ".thd",
                "A_ALAC" => ".caf",
                "A_VORBIS" => ".ogg",
                "A_PCM/INT/LIT" => ".wav",
                "A_PCM/INT/BIG" => ".wav",
                "A_PCM/FLOAT/IEEE" => ".wav",

                "S_TEXT/UTF8" => ".srt",
                "S_TEXT/ASS" => ".ass",
                "S_TEXT/SSA" => ".ssa",
                "S_TEXT/WEBVTT" => ".vtt",
                "S_VOBSUB" => ".sub",
                "S_HDMV/PGS" => ".sup",
                "S_DVBSUB" => ".sub",

                _ => ".bin"
            };
        }
        public async Task<int> ExtractMkvAsync(string mkvPathM,string outPathM,List<NachoStream> streams)
        {
            ProcessStartInfo psi = new()
            {
                FileName = MkvPath,
                UseShellExecute = false,
                CreateNoWindow = true,

                RedirectStandardOutput = true,
                RedirectStandardError = true,

                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };


            psi.ArgumentList.Add(mkvPathM);
            psi.ArgumentList.Add("tracks");

            int count = 1;
            foreach (var track in streams)
            {
                if(track.isChecked == true)
                {
                    //string outputPath;
                    //if(track.title != null)
                    //{
                    //     outputPath = System.IO.Path.Combine(outPathM, $"{track.title}-[Track{count}]{GetExtension(track)}");
                    //}
                    //else
                    //{
                    //    string Temp = System.IO.Path.GetFileNameWithoutExtension(track.file_name);
                    //    outputPath = System.IO.Path.Combine(outPathM, $"{Temp}-[Track{count}]{GetExtension(track)}");
                    //}

                    string Temp = System.IO.Path.GetFileNameWithoutExtension(track.file_name);
                    string outputPath = System.IO.Path.Combine(outPathM, $"{Temp}-[Track{count}]{GetExtension(track)}");
                    
                    psi.ArgumentList.Add($"{track.index}:{outputPath}");
                }
                count++;
            }

            Process currentProcess = null;

            try
            {
                currentProcess = new Process
                {
                    StartInfo = psi
                };

                process = currentProcess;

                currentProcess.Start();

                Task standardOutputTask = ReadMkvOutputAsync(currentProcess.StandardOutput,"stdout");

                Task standardErrorTask =ReadMkvOutputAsync(currentProcess.StandardError,"stderr");
                await currentProcess.WaitForExitAsync();

                await Task.WhenAll(standardOutputTask,standardErrorTask);

                int exitCode = currentProcess.ExitCode;

                if (exitCode != 0)
                {
                    DispatcherQueue.TryEnqueue(() =>
                    {
                        resultText.Text +=Environment.NewLine +$"mkvextract 解包失败，退出代码：{exitCode}";
                    });

                    return 1;
                }

                DispatcherQueue.TryEnqueue(() =>
                {
                    resultText.Text += Environment.NewLine +"mkvextract 解包完成。";
                    ProgressBarUI.Value = ProgressBarUI.Maximum;
                });
                return 0;
            }
            catch (Exception ex)
            {
                DispatcherQueue.TryEnqueue(() =>
                {
                    resultText.Text += Environment.NewLine + $"解包异常：{ex.Message}";
                });

                return 1;
            }
            finally
            {
                if (ReferenceEquals(process, currentProcess))
                {
                    process = null;
                }

                currentProcess?.Dispose();
            }
        }

        private async void StopButton_Click(object sender, RoutedEventArgs e)
        {
            if(process != null && !process.HasExited)
            {
                process.Kill(entireProcessTree:true);
                StopButton.Content = "停止中";
            }
            if(runTask != null)
            {
                await runTask;
            }
            if (_mainPage == null)
                _mutiPage.ReturnValue(true);
            if (_mutiPage == null)
                _mainPage.ReturnValue(true);
            Close();
        }

        private async void AppWindow_Closing(AppWindow sender, AppWindowClosingEventArgs args)
        {
            if (process != null && !process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                StopButton.Content = "停止中";
            }
            if (runTask != null)
            {
                await runTask;
            }
            if (_mainPage == null)
                _mutiPage.ReturnValue(true);
            if (_mutiPage == null)
                _mainPage.ReturnValue(true);

            Close();
        }
        
    }
}
