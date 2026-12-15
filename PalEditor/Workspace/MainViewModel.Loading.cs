using System.IO;
using System.Windows;
using System.Windows.Input;
using PalEditor.Util;
using UAssetAPI.Unversioned;
using UAssetAPI;
using static PalEditor.AssetCatalog;

namespace PalEditor
{
    /// <summary>构造时只加载三页。切换、保存、导出与重放都通过同一入口保证所需数据已就绪。</summary>
    public partial class MainViewModel
    {
        private Usmap _map = null!;
        private readonly HashSet<ModuleId> _initialized = new();
        private bool _buildingIndexReady;
        private bool _priceIndexReady;

        // 显式重载时恢复本会话已访问的模块。第一次启动不把上次用过的模块全部打开。
        private void LoadAllData()
        {
            try { ReloadWorkspace(); }
            catch (Exception ex) { ShowLoadError(ex); }
        }

        private void ReloadWorkspace()
        {
            var opened = _initialized.Except(ModuleAssets.Startup).ToArray();
            _initialized.Clear();
            _buildingIndexReady = _priceIndexReady = false;
            _map = new Usmap(AssetStore.Current.Mapping);
            using var cache = new LocalGameAssets(AssetStore.Current, ResolveGameDirectory);
            cache.Ensure(ModuleAssets.SeedFiles);
            ReadSkillTables(_map);
            BindSkills();
            LoadMonsterData();
            PalInfo.Build(MonsterItems);
            RefreshPartnerListsAfterNamesReady();
            _initialized.UnionWith(ModuleAssets.Startup);
            foreach (var module in opened) EnsureModule(module);
        }

        private string ResolveGameDirectory()
        {
            // 用户已设置目录时不悄悄改用另一份安装。仅空路径尝试自动识别，不打开自动导出。
            if (string.IsNullOrWhiteSpace(GamePakPath))
            {
                string path = AppSettings.DetectPalworldPakPath();
                if (!string.IsNullOrEmpty(path)) GamePakPath = path;
            }
            return GamePakPath;
        }

        private static void ShowLoadError(Exception ex) =>
            MessageBox.Show($"资源加载失败。\n{ex.GetBaseException().Message}", "加载模块",
                MessageBoxButton.OK, MessageBoxImage.Error);

        private bool TryOpenModule(ModuleId id)
        {
            try
            {
                EnsureModule(id);
                return true;
            }
            catch (Exception ex)
            {
                ShowLoadError(ex);
                return false;
            }
        }

        /// <summary>只在最后标记成功。某一张表损坏时，其他页可用，修复路径后可再次进入。</summary>
        private void EnsureModule(ModuleId id)
        {
            if (_initialized.Contains(id)) return;
            if (_initialized.Count == 0)
            {
                ReloadWorkspace();
                if (_initialized.Contains(id)) return;
            }

            var previous = Mouse.OverrideCursor;
            try
            {
                Mouse.OverrideCursor = Cursors.Wait;
                using var cache = new LocalGameAssets(AssetStore.Current, ResolveGameDirectory);
                cache.Ensure(ModuleAssets.Required(id));
                switch (id)
                {
                    case ModuleId.Partner:
                        LoadPartnerActivePage();
                        break;
                    case ModuleId.Npc:
                        LoadNpcData();
                        NpcInfo.Build(NpcItems);
                        PalInfo.RebuildShopCandidates();
                        break;
                    case ModuleId.Breeding:
                        _combiUniqueAsset = AssetVault.Load(CombiUniqueParamFile, _map);
                        LoadCombiUniqueData();
                        break;
                    case ModuleId.Spawner:
                        EnsureModule(ModuleId.Npc);
                        LoadSpawnerData();
                        break;
                    case ModuleId.BaseCamp:
                        EnsureBuildingIndex();
                        LoadBaseCampData();
                        break;
                    case ModuleId.Building:
                        EnsureBuildingIndex();
                        LoadBuildObjectData();
                        break;
                    case ModuleId.PalShop:
                        EnsureModule(ModuleId.Npc);
                        LoadShopCreateData();
                        break;
                    case ModuleId.ItemShop:
                        EnsureItemPrices();
                        LoadItemShopData();
                        break;
                    case ModuleId.Item:
                        EnsureItemPrices();
                        LoadEquipmentData();
                        break;
                    case ModuleId.Friendship:
                        LoadFriendshipData();
                        break;
                    case ModuleId.Technology:
                        EnsureBuildingIndex();
                        _techNameTextAsset = AssetVault.Load(TechNameTextFile, _map);
                        LoadTechData();
                        break;
                    case ModuleId.Arena:
                        EnsureModule(ModuleId.Npc);
                        _arenaSoloNPCAsset = AssetVault.Load(ArenaFile, _map);
                        LoadArenaSoloNPCData();
                        break;
                    default: throw new ArgumentOutOfRangeException(nameof(id));
                }
                _initialized.Add(id);
            }
            finally { Mouse.OverrideCursor = previous; }
        }

        private void EnsureBuildingIndex()
        {
            if (_buildingIndexReady) return;
            _mapObjectNameTextAsset = AssetVault.Load(MapObjectNameTextFile, _map);
            _buildObjectAsset = AssetVault.Load(BuildObjectDataFile, _map);
            MapObjectInfo.Build(_buildObjectAsset, _mapObjectNameTextAsset);
            _buildingIndexReady = true;
        }

        private void EnsureItemPrices()
        {
            if (_priceIndexReady) return;
            _staticItemDataAsset = AssetVault.Load(StaticItemDataAssetFile, _map);
            ItemInfo.BuildPrices(_staticItemDataAsset);
            _priceIndexReady = true;
        }

        private void ReadSkillTables(Usmap map)
        {
            // 独立 uasset 并行读取（共享只读 Usmap）；失败的可选资源返回 null
            var tMain = Task.Run(() => AssetVault.Load(MainAssetFile, map));
            var tPrice = Task.Run(() => AssetVault.Load(PriceTableFile, map));
            var tDesc = Task.Run(() => AssetVault.Load(DescTextFile, map));
            var tName = Task.Run(() => AssetVault.Load(NameTextFile, map));
            var tFirst = Task.Run(() => AssetVault.Load(PalFirstActivatedInfoFile, map));
            var tPartnerParam = Task.Run(() => AssetVault.Load(PartnerSkillParameterFile, map));
            var tWaza = Task.Run(() => AssetVault.Load(WazaDataTableFile, map));
            Task.WaitAll(tMain, tPrice, tDesc, tName, tFirst, tPartnerParam, tWaza);

            _mainAsset = tMain.Result;
            _priceTableAsset = tPrice.Result;
            _descTextAsset = tDesc.Result;
            _nameTextAsset = tName.Result;
            _palFirstActivatedInfoAsset = tFirst.Result;
            _partnerSkillParameterAsset = tPartnerParam.Result;
            _partnerSkillDatabaseAsset = null;
            _wazaAsset = tWaza.Result;
        }

        private void BindSkills()
        {
            // 词条相关mod（加载期间抑制脏标记）
            _suppressDirtyMarks = true;
            try
            {
                LoadMainData();
                LoadPriceTable();
                LoadDescText();
                LoadNameText();
                LinkRelatedData();
                // 被动（帕鲁固定被动/伙伴技能）
                LoadPalFirstActivatedInfo();
                LoadPartnerData();
                AttachPassiveAndPartnerDirtyTracking();
            }
            finally
            {
                _suppressDirtyMarks = false;
                _dirtyTables = DirtyTables.None;
            }
            // 技能名称依赖前面建立的文本索引。
            LoadWazaData();
            LinkRelatedWazaData();
        }

        private void RestoreAll()
        {
            var answer = MessageBox.Show("所有编辑过的内容都会重置,确定要继续吗？",
                "确认", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (answer != MessageBoxResult.Yes) return;
            try
            {
                AssetStore.Current.RestoreEdits();
                AppSettings.ClearModifiedSpawnerBps();
                ReloadWorkspace();
                MessageBox.Show("还原成功", "还原完成", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex) { ShowLoadError(ex); }
        }
    }
}
