using System.Windows;
using PalEditor.Util;
using static PalEditor.AssetCatalog;

namespace PalEditor
{
    /// <summary>
    /// 协调交互式保存和导出。模块顺序由 ModuleCatalog 决定，文件选择由 ExportPlanner 负责。
    /// </summary>
    public partial class MainViewModel
    {
        /// <summary>模块 ID 只在这里与界面的保存流程绑定，菜单和导出策略无需引用 ViewModel。</summary>
        private bool SaveModule(ModuleId id)
        {
            if (IsSyncingGamePak) throw new InvalidOperationException("正在同步游戏版本，请稍后重试。");
            EnsureModule(id);
            return SaveInitializedModule(id);
        }

        private bool SaveInitializedModule(ModuleId id) => id switch
        {
            ModuleId.Passive => SavePassiveCore(),
            ModuleId.Partner => SavePartnerActiveCore(),
            ModuleId.Waza => SaveWazaCore(),
            ModuleId.Monster => SaveMonsterCore(),
            ModuleId.Npc => SaveNpcCore(),
            ModuleId.Breeding => SaveCombiUniqueCore(),
            ModuleId.Spawner => SaveSpawnerCore(),
            ModuleId.BaseCamp => SaveBaseCampCore(),
            ModuleId.Building => SaveBuildObjectCore(),
            ModuleId.Item => SaveEquipmentCore(),
            ModuleId.PalShop => SaveShopCreateCore(),
            ModuleId.ItemShop => SaveItemShopCore(),
            ModuleId.Friendship => SaveFriendshipCore(),
            ModuleId.Arena => SaveArenaSoloNPCCore(),
            ModuleId.Technology => SaveTechCore(),
            _ => throw new ArgumentOutOfRangeException(nameof(id), id, "没有注册保存方法。")
        };

        /// <summary>直接保存、全部保存和导出前保存都使用同一份校验与落盘逻辑。</summary>
        private void SaveSingle(ModuleId id)
        {
            string title = ModuleCatalog.Get(id).Title;
            try
            {
                if (SaveModule(id))
                    MessageBox.Show($"{title}保存成功！", "保存完成", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"{title}保存失败。\n{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SaveAllData()
        {
            var failed = new List<string>();
            foreach (var module in ModuleCatalog.All.Where(m => _initialized.Contains(m.Id)))
            {
                try
                {
                    if (!SaveModule(module.Id))
                        failed.Add(module.Title + "（校验未通过）");
                }
                catch (Exception ex)
                {
                    failed.Add($"{module.Title}（{ex.Message}）");
                }
            }

            if (failed.Count == 0)
                MessageBox.Show("已加载模块保存成功！", "保存完成", MessageBoxButton.OK, MessageBoxImage.Information);
            else
                MessageBox.Show("以下模块保存失败。\n" + string.Join("\n", failed),
                    "保存完成", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        private void ExportBatchMod()
        {
            var choices = ModuleCatalog.All.Select(ExportPlanner.Describe).ToList();
            var window = new BatchExportWindow(choices) { Owner = Application.Current.MainWindow };
            if (window.ShowDialog() == true)
                ExportModules(window.GetSelectedBatches().Select(batch => batch.Module), window.SplitPack);
        }

        private void ExportSingle(ModuleId id) => ExportModules([id], split: true, singleCommand: true);

        /// <summary>保留旧版伙伴技能单独导出的条件，只有数据库成功加载后才随绑定表一起导出。</summary>
        private void ExportModules(IEnumerable<ModuleId> selection, bool split, bool singleCommand = false)
        {
            try
            {
                bool CanInclude(string path) => singleCommand && path == PartnerSkillDatabaseFile
                    ? _partnerSkillDatabaseAsset?.Exports != null
                    : FileManage.Exists(path);

                // 批量导出可直接选择尚未访问的页面。在修改任何文件之前先完成初始化。
                var selected = selection.Distinct().ToList();
                foreach (var id in selected) EnsureModule(id);
                var batches = ExportPlanner.Prepare(selected, SaveModule,
                    () => AppSettings.ModifiedSpawnerBps, CanInclude, singleCommand);
                PakBatchExporter.Export(batches, split, GetAutoExportDir());
            }
            catch (Exception ex)
            {
                MessageBox.Show($"导出失败。\n{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>未启用直接导出或目标目录无效时，由打包器显示保存对话框。</summary>
        private string? GetAutoExportDir()
        {
            if (AutoExportEnabled && IsGamePakPathValid)
                return _gamePakPath;
            return null;
        }
    }
}
