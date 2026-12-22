using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using Velopack;

namespace Lilac
{
    internal sealed partial class Companion
    {
        internal static readonly string CurrentVersion =
            Assembly.GetExecutingAssembly().GetName().Version.ToString(3);

        private UpdateManager updater;
        private UpdateInfo available;
        private UpdateWindow updateWindow;
        private bool checking;
        private CancellationTokenSource download;
        private readonly DispatcherTimer updateTimer =
            new DispatcherTimer(DispatcherPriority.Background);
        private string updateStatus = "从 GitHub 获取稳定版";
        private int downloadPercent;
        private bool warned;
        private bool canStartOnLogin;

        private bool HasUpdate => available != null;
        private static int Today => (int)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalDays;

        private void InitUpdates()
        {
            try
            {
                var manager = new UpdateManager(new SignedGitHubSource());
                if (manager.IsInstalled)
                {
                    updater = manager;
                    canStartOnLogin = !manager.IsPortable;
                    updateTimer.Interval = TimeSpan.FromSeconds(12);
                    updateTimer.Tick += AutoCheck;
                    if (Config.CheckUpdates)
                        updateTimer.Start();
                }
            }
            catch (Exception e) { Trace.TraceWarning(e.Message); }
        }

        private void StopUpdates()
        {
            updateTimer.Stop();
            updateTimer.Tick -= AutoCheck;
            download?.Cancel();
            updateWindow?.Close();
        }

        private void ToggleChecks()
        {
            Config.CheckUpdates = !Config.CheckUpdates;
            Save();
            if (Config.CheckUpdates && updater != null)
            {
                updateTimer.Interval = TimeSpan.FromSeconds(12);
                updateTimer.Start();
            }
            else
                updateTimer.Stop();
        }

        private async void AutoCheck(object sender, EventArgs args)
        {
            updateTimer.Interval = TimeSpan.FromHours(1);
            if (shut || !Config.CheckUpdates || Config.LastCheckDay == Today || checking ||
                HasUpdate || hiddenByFullscreen || download != null)
                return;
            await CheckAsync();
        }

        private async Task CheckAsync()
        {
            if (updater == null || checking || download != null || shut)
                return;
            checking = true;
            warned = false;
            Config.LastCheckDay = Today;
            UpdateView();
            try
            {
                var result = await updater.CheckForUpdatesAsync();
                if (shut)
                    return;
                available = result;
                updateStatus = result == null ? "已经是最新版本了" : "发现新版本";
                if (result != null && tray != null)
                    tray.Text = "GPT小姐 · 有新版本，右键查看";
            }
            catch (Exception ex) { UpdateError(ex); }
            finally { checking = false; UpdateView(); }
        }

        private void UpdateError(Exception error)
        {
            warned = true;
            var reason = error.GetBaseException();
            updateStatus = reason is CryptographicException || reason is InvalidDataException ||
                reason is FormatException || reason is Newtonsoft.Json.JsonException ||
                reason is Velopack.Exceptions.ChecksumFailedException
                ? "校验失败，已停止更新"
                : "暂时无法更新，请稍后再试";
            Trace.TraceWarning(reason.Message);
        }

        private async Task InstallAsync()
        {
            if (download != null || checking || available == null || shut)
                return;
            if (MessageBox.Show(updateWindow, "下载完成后，GPT小姐会保存设置并重新启动。\n现在更新到 " +
                available.TargetFullRelease.Version + " 吗？", "确认更新", MessageBoxButton.OKCancel,
                MessageBoxImage.Question, MessageBoxResult.Cancel) != MessageBoxResult.OK)
                return;

            download = new CancellationTokenSource();
            var token = download.Token;
            var release = available;
            downloadPercent = 0;
            warned = false;
            UpdateView();
            var progress = new Progress<int>(percent =>
            {
                if (shut || download == null)
                    return;
                downloadPercent = Math.Min(100, Math.Max(0, percent));
                UpdateView();
            });
            try
            {
                await updater.DownloadUpdatesAsync(release, ((IProgress<int>)progress).Report, token);
                token.ThrowIfCancellationRequested();
                if (shut)
                    return;
                Save();
                updater.WaitExitThenApplyUpdates(release.TargetFullRelease, silent: true, restart: true);
                Close();
            }
            catch (OperationCanceledException) { updateStatus = "已取消下载"; }
            catch (Exception ex)
            {
                available = null;
                UpdateError(ex);
            }
            finally
            {
                download.Dispose();
                download = null;
                UpdateView();
            }
        }

        private void UpdateView()
        {
            if (shut || updateWindow == null)
                return;
            var target = available?.TargetFullRelease;
            string header = updateStatus;
            string text = "日常互动在本机运行。联网只用于检查版本和下载更新。";
            string action = "检查更新";
            if (updater == null)
            {
                header = "本地编译版";
                text = "安装版和完整解压的便携版支持应用内更新。";
                action = "查看最新版";
            }
            else if (checking)
            {
                header = "正在查看新版本…";
                action = "检查中";
            }
            else if (download != null)
            {
                header = "正在更新到 " + target.Version;
                text = "下载与校验   " + downloadPercent + "%";
                action = "取消下载";
            }
            else if (target != null)
            {
                header = "新版本  " + target.Version + "  ·  " + (target.Size / 1048576.0).ToString("0.0") + " MB";
                text = (target.NotesMarkdown ?? "修复与改进").Trim();
                action = "下载并重启";
            }
            else if (warned)
            {
                text = "当前版本可以照常使用。也可以前往发布页查看详情。";
                action = "重新检查";
            }
            updateWindow.Present(header, text, action, !checking, download != null ? (int?)downloadPercent : null);
        }

        private async void UpdateAction()
        {
            if (download != null)
            {
                download.Cancel();
                return;
            }
            if (updater == null)
            {
                OpenWeb(SignedGitHubSource.Latest);
                return;
            }
            if (HasUpdate)
                await InstallAsync();
            else
                await CheckAsync();
        }

        private void ShowUpdates(bool check)
        {
            if (shut)
                return;
            if (updateWindow == null)
            {
                updateWindow = new UpdateWindow(UpdateAction);
                updateWindow.Closed += delegate
                {
                    updateWindow = null;
                };
                UpdateView();
                updateWindow.Show();
            }
            if (updateWindow.WindowState == WindowState.Minimized)
                updateWindow.WindowState = WindowState.Normal;
            updateWindow.Activate();
            if (check && !HasUpdate && download == null && updater != null)
                _ = CheckAsync();
        }

        internal static void OpenWeb(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch { MessageBox.Show("请在浏览器中打开\n" + url, "MissGPT"); }
        }

        private void StartupOption(System.Windows.Forms.ToolStripItemCollection menuItems)
        {
            if (!canStartOnLogin)
                return;
            try
            {
                Add(menuItems, "开机自启", delegate
                {
                    try
                    {
                        Startup.Set(!Startup.Enabled);
                    }
                    catch { MessageBox.Show("未能修改启动设置。", "MissGPT"); }
                }, Startup.Enabled);
            }
            catch (Exception e) { Trace.TraceWarning(e.Message); }
        }
    }
}
