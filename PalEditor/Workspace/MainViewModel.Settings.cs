using System.IO;
using System.Windows.Input;
using System.Windows;
using PalEditor.Util;

namespace PalEditor
{
    /// <summary>
    /// 游戏路径、自动导出和本工具生成的模组管理。设置通过 AppSettings 持久化。
    /// </summary>
    public partial class MainViewModel
    {
        // 游戏 Pak 路径（Steam 版 Palworld 的 ...\Palworld\Pal\Content\Paks）
        private string _gamePakPath = AppSettings.GamePakPath;

        public string GamePakPath
        {
            get => _gamePakPath;
            set
            {
                if (_gamePakPath == value) return;
                _gamePakPath = value;
                AppSettings.GamePakPath = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsGamePakPathValid));
                OnPropertyChanged(nameof(PakPathStatusText));
                // 路径一旦失效，自动关闭“直接导出”，避免误导出到错误位置。
                if (!IsGamePakPathValid && AppSettings.AutoExportEnabled)
                {
                    AppSettings.AutoExportEnabled = false;
                    OnPropertyChanged(nameof(AutoExportEnabled));
                }
                AppSettings.Save();
                CommandManager.InvalidateRequerySuggested();
            }
        }

        /// <summary>当前填写的路径是否为合法的游戏 Pak 目录。</summary>
        public bool IsGamePakPathValid => AppSettings.IsValidGamePakPath(_gamePakPath);

        /// <summary>路径状态提示文本（供设置页显示）。</summary>
        public string PakPathStatusText
        {
            get
            {
                if (string.IsNullOrWhiteSpace(_gamePakPath))
                    return "首次使用其他模块会自动查找游戏，也可以手动填入 Palworld\\Pal\\Content\\Paks。";
                return IsGamePakPathValid
                    ? "路径有效，可勾选“直接导出到该路径”。"
                    : "路径无效：应以 ...\\Palworld\\Pal\\Content\\Paks 结尾且目录存在。";
            }
        }

        public bool ShowGamePakSyncProgress => IsSyncingGamePak || GamePakSyncPercent > 0;
        private bool _isSyncingGamePak;

        public bool IsSyncingGamePak
        {
            get => _isSyncingGamePak;
            private set
            {
                if (_isSyncingGamePak == value) return;
                _isSyncingGamePak = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(ShowGamePakSyncProgress));
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private string _gamePakSyncStatus = "";

        public string GamePakSyncStatus
        {
            get => _gamePakSyncStatus;
            private set { _gamePakSyncStatus = value ?? ""; OnPropertyChanged(); }
        }
        private double _gamePakSyncPercent;

        public double GamePakSyncPercent
        {
            get => _gamePakSyncPercent;
            private set
            {
                _gamePakSyncPercent = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(ShowGamePakSyncProgress));
            }
        }
        private bool _gamePakSyncIndeterminate;

        public bool GamePakSyncIndeterminate
        {
            get => _gamePakSyncIndeterminate;
            private set { _gamePakSyncIndeterminate = value; OnPropertyChanged(); }
        }

        private bool _autoExportEnabled = AppSettings.AutoExportEnabled;

        public bool AutoExportEnabled
        {
            get => _autoExportEnabled;
            set
            {
                if (!value)
                {
                    _autoExportEnabled = false;
                    AppSettings.AutoExportEnabled = false;
                    OnPropertyChanged();
                    AppSettings.Save();
                    return;
                }
                // 开启前必须先有合法路径。
                if (!IsGamePakPathValid)
                {
                    MessageBox.Show("填写有效的游戏路径后再勾选。",
                        "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    OnPropertyChanged(); // 重置 UI 勾选状态
                    return;
                }
                _autoExportEnabled = true;
                AppSettings.AutoExportEnabled = true;
                OnPropertyChanged();
                AppSettings.Save();
            }
        }

        /// <summary>“自动识别路径”：扫描常见 Steam 安装位置，命中 Palworld 的 Paks 目录后填入输入框。</summary>
        private void DetectAndSetPakPath()
        {
            string detected = AppSettings.DetectPalworldPakPath();
            if (string.IsNullOrEmpty(detected))
            {
                MessageBox.Show("未自动找到 Palworld 的 Paks 目录。\n请确认 Steam 安装在常见路径，或手动填写路径。",
                    "自动识别", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            GamePakPath = detected; // 触发属性逻辑（更新校验状态并持久化）
            MessageBox.Show($"已识别并填入路径：\n{detected}", "自动识别成功",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        /// <summary>“删除 Mod”：删除游戏 Pak 目录下所有 kzy_ 前缀的 pak 文件（路径须合法）。</summary>
        private void DeleteMods()
        {
            if (!IsGamePakPathValid)
            {
                MessageBox.Show("游戏 Pak 路径无效，无法删除。", "提示",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            try
            {
                var files = Directory.GetFiles(_gamePakPath, PakBatchExporter.PakPrefix + "*.pak", SearchOption.TopDirectoryOnly);
                if (files.Length == 0)
                {
                    MessageBox.Show("该目录下没有找到可删除的模组文件。", "提示",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                var r = MessageBox.Show($"确定删除 {files.Length} 个模组文件吗？\n删除后对应改动将失效。",
                    "确认删除 Mod", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (r != MessageBoxResult.Yes) return;

                int ok = 0;
                foreach (var f in files)
                {
                    try { File.Delete(f); ok++; }
                    catch { /* 忽略单个删除失败（如被占用） */ }
                }
                MessageBox.Show($"已删除 {ok}/{files.Length} 个 pak 文件。", "完成",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"删除时出错:\n{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
