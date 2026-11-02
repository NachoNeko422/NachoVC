using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.Windows.AppLifecycle;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text;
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

    public class SRule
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

    public sealed partial class Start : Window
    {
        private Video _mainPage;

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

            rule = JsonConvert.DeserializeObject<SRule>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "VideoCFG.json")));
            File.Delete(Path.Combine(AppContext.BaseDirectory, "VideoCFG.json"));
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

        int result;
        public SRule rule;
        public string ffmpegPath = Path.Combine(AppContext.BaseDirectory, "Assets", "ffmpeg", "bin", "ffmpeg.exe");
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
            _mainPage.ReturnValue(true);
            Close();
        }
    }
}
