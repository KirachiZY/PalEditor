using System.Windows.Threading;
using System.Windows;
using PalEditor.Util;

namespace PalEditor
{
    /// <summary>
    /// 从游戏主包重建两份工作资源。这里不更新映射文件，也不自动重放旧快照。
    /// </summary>
    public partial class MainViewModel
    {
        /// <summary>从游戏提取会覆盖两份资产。同步前明确提示未保存的改动会丢失。</summary>
        private async void StartSyncGamePak()
        {
            if (IsSyncingGamePak) return;
            if (!IsGamePakPathValid)
            {
                MessageBox.Show("请先填写有效的游戏 Pak 路径（...\\Palworld\\Pal\\Content\\Paks）。",
                    "无法同步版本", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var confirm = MessageBox.Show(
                "将从游戏主包 Pal-Windows.pak 提取原版配表，只更新启动资源和本地已使用的配表，覆盖对应编辑副本。\n" +
                "当前未保存的编辑会丢失。\n\n" +
                "提取完成后，若要保留以前保存过的修改，请再点「同步历史更改」。\n\n是否继续？",
                "同步版本", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (confirm != MessageBoxResult.Yes) return;

            IsSyncingGamePak = true;
            GamePakSyncIndeterminate = true;
            GamePakSyncPercent = 0;
            GamePakSyncStatus = "正在提取";

            var dispatcher = Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;
            var progress = new Progress<GamePakSyncProgress>(p =>
            {
                GamePakSyncIndeterminate = p.IsIndeterminate;
                GamePakSyncPercent = p.Percent;
                GamePakSyncStatus = p.Message;
            });

            try
            {
                string paksDir = GamePakPath;
                var result = await Task.Run(() => GamePakSync.Run(paksDir, progress, CancellationToken.None));
                await dispatcher.InvokeAsync(ReloadWorkspace);
                GamePakSyncIndeterminate = false;
                GamePakSyncPercent = 100;
                // 提取器允许跳过个别读取失败的条目，不能将部分覆盖报告为整批成功。
                if (result.FilesSkipped > 0)
                {
                    GamePakSyncStatus = "部分文件未同步";
                    MessageBox.Show($"主包中有 {result.FilesSkipped} 个文件未能读取。请检查游戏文件后重新同步，再导出模组。",
                        "同步版本", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                GamePakSyncStatus = "已经同步";
                MessageBox.Show(
                    "已经同步。\n若要继续使用以前保存的修改，请再点「同步历史更改」。",
                    "同步版本", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                GamePakSyncIndeterminate = false;
                GamePakSyncStatus = "同步失败";
                MessageBox.Show("从游戏主包同步失败：\n" + ex.Message, "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsSyncingGamePak = false;
            }
        }
    }
}
