using System.IO;
using System.Windows;
using PalEditor.Util;
using UAssetAPI.ExportTypes;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.PropertyTypes.Structs;
using static PalEditor.AssetCatalog;
using static PalEditor.SnapshotPaths;

namespace PalEditor
{
    /// <summary>
    /// 重放已经保存的模型。先由 Origin 恢复工作区，再按模块写入，最后重载界面。旧快照可能不包含新版字段。
    /// </summary>
    public partial class MainViewModel
    {
        // 用户主动选择“同步更改”时才显示结果对话框。
        private void SyncVersions() => SyncVersions(silent: false);

        /// <param name="silent">启动自动同步时为 true：无 JSON / 成功 / 失败均不弹窗。</param>
        private void SyncVersions(bool silent)
        {
            if (!AssetMask.HasVmSyncData())
            {
                if (!silent)
                {
                    MessageBox.Show("没有上次保存的修改信息，无需同步", "无法同步",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                return;
            }
            try
            {
                // 从未打开过的页可能带有从旧版本迁入的快照。先准备这些页，再恢复原版。
                foreach (var (module, snapshot) in SnapshotModules)
                    if (FileManage.Exists(snapshot)) EnsureModule(module);
                AssetStore.Current.RestoreEdits();
                ReplayPassives();
                ReplayMonsters();
                ReplaySkillsAndArena();
                ReplayNpcAndSpawner();
                ReplayBaseAndBuilding();
                ReplayItems();
                ReplayShops();
                ReplayProgressAndBreeding();

                ReloadWorkspace();
                Application.Current.Dispatcher.Invoke(() =>
                {
                    OnPropertyChanged(nameof(Items));
                    OnPropertyChanged(nameof(WazaItems));
                    OnPropertyChanged(nameof(MonsterItems));
                    OnPropertyChanged(nameof(ArenaSoloNPCItems));
                    OnPropertyChanged(nameof(FilteredArenaSoloNPCItems));
                });
                if (!silent)
                {
                    MessageBox.Show("修改内容已同步到当前配表。", "成功",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                if (!silent)
                {
                    MessageBox.Show("同步更改失败。\n" + ex.GetBaseException().Message, "错误",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
                else
                {
                    // 静默同步失败时回退到已加载的资源，避免界面停在半同步状态
                    try { LoadAllData(); } catch { /* 忽略 */ }
                }
            }

        }

        private static readonly (ModuleId Module, string Snapshot)[] SnapshotModules =
        [
            (ModuleId.Arena, ArenaJson), (ModuleId.Npc, NpcParamJson), (ModuleId.Spawner, SpawnerJson),
            (ModuleId.BaseCamp, BaseCampLevelJson), (ModuleId.Building, BuildObjectDataJson),
            (ModuleId.Item, EquipmentItemJson), (ModuleId.PalShop, ShopCreateJson),
            (ModuleId.ItemShop, ItemShopCreateJson), (ModuleId.Friendship, FriendshipJson),
            (ModuleId.Technology, TechJson), (ModuleId.Breeding, CombiUniqueParamJson)
        ];

        private void ReplayPassives()
        {
            if (FileManage.Exists(MainAssetJson))
            {
                Items = SnapshotReader.LoadPassiveItemsFromJson(FileManage.ReadAllText(MainAssetJson));

                SyncRelatedData();
                UpdateMainAsset();
                UpdatePriceTableAsset();
                UpdateDescTextAsset();
                UpdateNameTextAsset();
                AssetVault.Save(_mainAsset, MainAssetFile);
                AssetVault.Save(_priceTableAsset, PriceTableFile);
                AssetVault.Save(_descTextAsset, DescTextFile);
                AssetVault.Save(_nameTextAsset, NameTextFile);

                // 帕鲁固定被动（伙伴技能）介绍文本表：与词条一同重新应用 JSON 中的编辑。
                // 否则版本同步（导入）用 Origin 覆盖 Editor 后，被动描述改动会被静默丢弃。
                // 注意：该描述仅在内存的 _partnerGroups / _palFirstActivatedInfoList 中，
                // 不进入 MainAssetJson，因此必须在此随词条同步一并写回，才能“维护起来”。
                if (_palFirstActivatedInfoAsset?.Exports != null)
                {
                    UpdatePalFirstActivatedInfoAsset();
                    AssetVault.Save(_palFirstActivatedInfoAsset, PalFirstActivatedInfoFile);
                }
            }
        }

        private void ReplayMonsters()
        {
            if (FileManage.Exists(MonsterParamJson))
            {
                MonsterItems = SnapshotReader.LoadCollection<MonsterItem>(MonsterParamJson);
                foreach (var m in MonsterItems)
                {
                    m.PropertyChanged -= MonsterItem_OnPropertyChanged;
                    m.PropertyChanged += MonsterItem_OnPropertyChanged;
                }
                SyncMonsterData();
                UpdateMonsterParamAsset();
                UpdateMonsterTitleAsset();
                UpdateMonsterNameAsset();

                // 确保掌握技能资产已加载
                if (_wazaMasterLevelAsset == null)
                    _wazaMasterLevelAsset = AssetVault.Load(WazaMasterLevelFile, _map);
                UpdateWazaMasterLevelAsset();

                AssetVault.Save(_monsterParamAsset, MonsterParamFile);
                AssetVault.Save(_monsterTitleAsset, MonsterTitleFile);
                AssetVault.Save(_monsterNameAsset, MonsterNameFile);
                AssetVault.Save(_wazaMasterLevelAsset, WazaMasterLevelFile);

                // 帕鲁介绍（长描述）：重新应用 JSON 中的编辑
                if (_palLongDescAsset == null)
                    _palLongDescAsset = AssetVault.Load(PalLongDescFile, _map);
                UpdatePalLongDescAsset();
                AssetVault.Save(_palLongDescAsset, PalLongDescFile);

                // 掉落物品：Origin 覆盖后重新加载资产，并重新应用 JSON 中的掉落编辑
                _palDropItemAsset = AssetVault.Load(PalDropItemFile, _map);
                UpdatePalDropItemAsset();
                AssetVault.Save(_palDropItemAsset, PalDropItemFile);

                PalInfo.Build(MonsterItems);
                PalInfo.RebuildShopCandidates();
                RefreshPartnerListsAfterNamesReady();
            }
        }

        private void ReplaySkillsAndArena()
        {
            if (FileManage.Exists(WazaDataTableJson))
            {
                WazaItems = SnapshotReader.LoadCollection<WazaItem>(WazaDataTableJson);
                UpdateWazaAsset();
                AssetVault.Save(_wazaAsset, WazaDataTableFile);
            }

            if (FileManage.Exists(ArenaJson))
            {
                ArenaSoloNPCItems = SnapshotReader.LoadCollection<ArenaSoloNPCItem>(ArenaJson);
                ArenaRows.UpdateArenaSoloNPCAsset(_arenaSoloNPCAsset, ArenaSoloNPCItems);
                AssetVault.Save(_arenaSoloNPCAsset, ArenaFile);
            }
        }

        private void ReplayNpcAndSpawner()
        {
            // NPC（人类参数）
            SyncReapplyModule(NpcParamJson,
                () => NpcItems = SnapshotReader.LoadCollection<NpcItem>(NpcParamJson),
                () =>
                {
                    _npcParamAsset = AssetVault.Load(NpcParamFile, _map);
                    UpdateNpcParamAsset();
                    AssetVault.Save(_npcParamAsset, NpcParamFile);
                });

            // 怪物分布（DT + 已修改的 Sheets BP）
            SyncReapplyModule(SpawnerJson,
                () =>
                {
                    _spawnerSuppressDirty = true;
                    try
                    {
                        SpawnerItems = SnapshotReader.LoadCollection<SpawnerItem>(SpawnerJson);
                        foreach (var item in SpawnerItems)
                            HookSpawnerItemDirty(item);
                    }
                    finally { _spawnerSuppressDirty = false; }
                },
                () =>
                {
                    _spawnerAsset = AssetVault.Load(SpawnerFile, _map);
                    UpdateSpawnerAsset();
                    AssetVault.Save(_spawnerAsset, SpawnerFile);
                    // 启动同步：仅回写配置中已标记修改的蓝图
                    var written = SaveSpawnerValuesToSheetsBps(AppSettings.ModifiedSpawnerBps);
                    if (written.Count > 0)
                        AppSettings.MarkSpawnerBpsModified(written);
                });
        }

        private void ReplayBaseAndBuilding()
        {
            // 基地（等级 + 任务，共用一个模型）
            SyncReapplyModule(BaseCampLevelJson,
                () => BaseCampItems = SnapshotReader.LoadCollection<BaseCampItem>(BaseCampLevelJson),
                () =>
                {
                    _baseCampLevelAsset = AssetVault.Load(BaseCampLevelFile, _map);
                    _baseCampTaskAsset = AssetVault.Load(BaseCampTaskFile, _map);
                    UpdateBaseCampAssets();
                    AssetVault.Save(_baseCampLevelAsset, BaseCampLevelFile);
                    AssetVault.Save(_baseCampTaskAsset, BaseCampTaskFile);
                });

            // 建造物
            SyncReapplyModule(BuildObjectDataJson,
                () => BuildObjectItems = SnapshotReader.LoadCollection<BuildObjectItem>(BuildObjectDataJson),
                () =>
                {
                    _buildObjectAsset = AssetVault.Load(BuildObjectDataFile, _map);
                    UpdateBuildObjectAssets();
                    AssetVault.Save(_buildObjectAsset, BuildObjectDataFile);
                });
        }

        private void ReplayItems()
        {
            // 装备：写回 DataAsset + 物品名文本表
            SyncReapplyModule(EquipmentItemJson,
                () =>
                {
                    EquipmentItems = SnapshotReader.LoadCollection<WeaponItem>(EquipmentItemJson);
                    foreach (var it in EquipmentItems)
                    {
                        if (it == null || string.IsNullOrEmpty(it.RowName)) continue;
                        if (string.IsNullOrEmpty(it.NameText))
                            it.NameText = ItemInfo.GetWeaponDisplayName(it.RowName);
                        else
                            ItemInfo.SetName(it.RowName, it.NameText);
                        it.PropertyChanged -= EquipmentItem_PropertyChanged;
                        it.PropertyChanged += EquipmentItem_PropertyChanged;
                    }
                },
                () =>
                {
                    _staticItemDataAsset = AssetVault.Load(StaticItemDataAssetFile, _map);
                    _itemNameTextAsset = AssetVault.Load(ItemNameTextFile, _map);
                    UpdateStaticItemDataAsset();
                    UpdateItemNameTextAsset();
                    AssetVault.Save(_staticItemDataAsset, StaticItemDataAssetFile);
                    AssetVault.Save(_itemNameTextAsset, ItemNameTextFile);
                });
        }

        private void ReplayShops()
        {
            // 商店
            SyncReapplyModule(ShopCreateJson,
                () => ShopCreateItems = SnapshotReader.LoadCollection<PalShopItem>(ShopCreateJson),
                () =>
                {
                    _shopCreateAsset = AssetVault.Load(ShopCreateFile, _map);
                    UpdateShopCreateAssets();
                    AssetVault.Save(_shopCreateAsset, ShopCreateFile);
                });

            // 物品商店（Create + Lottery 共用 ItemShopCreateJson 作为版本标记；任一 JSON 存在即两边一起回写）
            SyncReapplyModule(ItemShopCreateJson,
                () =>
                {
                    ItemShopCreateItems = SnapshotReader.LoadCollection<ItemShopCreateItem>(ItemShopCreateJson);
                    if (FileManage.Exists(ItemShopLotteryJson))
                        ItemShopLotteryItems = SnapshotReader.LoadCollection<ItemShopLotteryItem>(ItemShopLotteryJson);
                },
                () =>
                {
                    _itemShopCreateAsset = AssetVault.Load(ItemShopCreateFile, _map);
                    _itemShopLotteryAsset = AssetVault.Load(ItemShopLotteryFile, _map);
                    // 模板需从已加载表中取，供 Update 克隆
                    _itemShopProductTemplate = null;
                    _itemShopLotteryEntryTemplate = null;
                    if (_itemShopCreateAsset.Exports[0] is DataTableExport ce)
                        _itemShopProductTemplate = ce.Table.Data.SelectMany(r => r.Value)
                            .OfType<ArrayPropertyData>().Where(a => a.Name.ToString() == "productDataArray")
                            .SelectMany(a => a.Value).OfType<StructPropertyData>().FirstOrDefault();
                    if (_itemShopLotteryAsset.Exports[0] is DataTableExport le)
                        _itemShopLotteryEntryTemplate = le.Table.Data.SelectMany(r => r.Value)
                            .OfType<ArrayPropertyData>().Where(a => a.Name.ToString() == "lotteryDataArray")
                            .SelectMany(a => a.Value).OfType<StructPropertyData>().FirstOrDefault();
                    UpdateItemShopCreateAssets();
                    UpdateItemShopLotteryAssets();
                    AssetVault.Save(_itemShopCreateAsset, ItemShopCreateFile);
                    AssetVault.Save(_itemShopLotteryAsset, ItemShopLotteryFile);
                });
        }

        private void ReplayProgressAndBreeding()
        {
            // 亲密度
            SyncReapplyModule(FriendshipJson,
                () => FriendshipItems = SnapshotReader.LoadCollection<FriendshipItem>(FriendshipJson),
                () =>
                {
                    _friendshipAsset = AssetVault.Load(FriendshipFile, _map);
                    UpdateFriendshipAssets();
                    AssetVault.Save(_friendshipAsset, FriendshipFile);
                });

            // 科技
            SyncReapplyModule(TechJson,
                () => TechItems = SnapshotReader.LoadCollection<TechItem>(TechJson),
                () =>
                {
                    _techAsset = AssetVault.Load(TechFile, _map);
                    UpdateTechAssets();
                    AssetVault.Save(_techAsset, TechFile);
                });

            // 配种
            SyncReapplyModule(CombiUniqueParamJson,
                () => CombiUniqueItems = SnapshotReader.LoadCollection<CombiUniqueItem>(CombiUniqueParamJson),
                () =>
                {
                    _combiUniqueAsset = AssetVault.Load(CombiUniqueParamFile, _map);
                    UpdateCombiUniqueAsset();
                    AssetVault.Save(_combiUniqueAsset, CombiUniqueParamFile);
                });
        }

        /// <summary>
        /// 同步更改时，将单个模块上次保存的 JSON 编辑重新回写到已用 Origin 覆盖的资产中。
        /// 直接复用各模块 Save 路径的 Update*Asset 逻辑，保证 还原/清空 语义与正常保存完全一致：
        /// 字段为 None 保持 None；为 0 / 空字符串 保持 0 / 空字符串；对象成员被移除则直接从父对象删除。
        /// 不修改稳定的 UpdatePropertyValue。单个模块失败不影响其余模块。
        /// </summary>
        private void SyncReapplyModule(string jsonPath, Action loadModel, Action applyAndWrite)
        {
            if (!FileManage.Exists(jsonPath)) return;
            try
            {
                loadModel();
                applyAndWrite();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"同步 {Path.GetFileName(jsonPath)} 失败。\n{ex.Message}",
                    "警告", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}
