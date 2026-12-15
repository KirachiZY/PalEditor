using PalEditor.Util;
using UAssetAPI.ExportTypes;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.PropertyTypes.Structs;
using UAssetAPI.UnrealTypes;
using static PalEditor.AssetCatalog;
using static PalEditor.SnapshotPaths;

namespace PalEditor
{
    /// <summary>
    /// 按脏标记写入词条、价格和本地化表。新增行沿用原表模板，保留未开放编辑的属性。
    /// </summary>
    public partial class MainViewModel
    {
        /// <summary>主表换绑可能额外标记伙伴参数表，写入后再清除本轮脏标记。</summary>
        private bool SavePassiveCore()
        {
            const DirtyTables passiveMask =
                DirtyTables.PassiveMain | DirtyTables.PassivePrice | DirtyTables.PassiveDesc |
                DirtyTables.NameText | DirtyTables.PalFirstActivated;
            var dirty = _dirtyTables & passiveMask;
            if (dirty == DirtyTables.None)
            {
                LastSaveTime = DateTime.Now;
                return true;
            }

            SyncRelatedData(dirty);

            if ((dirty & DirtyTables.PassiveMain) != 0)
            {
                UpdateMainAsset();
                AssetVault.Save(_mainAsset, MainAssetFile);
                // 共享被动行分叉时会改写 Parameter 绑定，需一并落盘
                if ((_dirtyTables & DirtyTables.PartnerParameter) != 0
                    && _partnerSkillParameterAsset?.Exports != null)
                {
                    AssetVault.Save(_partnerSkillParameterAsset, PartnerSkillParameterFile);
                    ClearDirty(DirtyTables.PartnerParameter);
                }
            }

            if ((dirty & (DirtyTables.PassiveMain | DirtyTables.PassivePrice |
                          DirtyTables.PassiveDesc | DirtyTables.NameText)) != 0)
                FileManage.WriteJson(MainAssetJson, Items);

            if ((dirty & DirtyTables.PassivePrice) != 0)
            {
                UpdatePriceTableAsset();
                AssetVault.Save(_priceTableAsset, PriceTableFile);
            }

            if ((dirty & DirtyTables.PassiveDesc) != 0)
            {
                UpdateDescTextAsset();
                AssetVault.Save(_descTextAsset, DescTextFile);
            }

            if ((dirty & DirtyTables.NameText) != 0)
            {
                UpdateNameTextAsset();
                AssetVault.Save(_nameTextAsset, NameTextFile);
            }

            if ((dirty & DirtyTables.PalFirstActivated) != 0
                && _palFirstActivatedInfoAsset?.Exports != null)
            {
                UpdatePalFirstActivatedInfoAsset();
                AssetVault.Save(_palFirstActivatedInfoAsset, PalFirstActivatedInfoFile);
            }

            ClearDirty(passiveMask);
            LastSaveTime = DateTime.Now;
            return true;
        }

        private void UpdateMainAsset()
        {
            if (_mainAsset.Exports[0] is not DataTableExport dataTableExport) return;

            // 先拆开撞车的 RowName / 描述·名称 Override 键，再写主表
            RepairDuplicatePassiveIdentityKeys();

            var rowsByName = new Dictionary<string, StructPropertyData>(StringComparer.OrdinalIgnoreCase);
            foreach (var row in dataTableExport.Table.Data)
                rowsByName[row.Name.ToString()] = row;

            // 新建词条须克隆 SortDisplayable 模板；Data[0] 常为 TestSkill/Accuracy* 等隐藏行，
            // 用错模板易污染字段，重载后列表里冒出大量怪名「词条」。
            var displayableTemplate = FindSortDisplayableTemplateRow(dataTableExport)
                                      ?? dataTableExport.Table.Data[0];

            for (int i = 0; i < Items.Count; i++)
            {
                string rowName = Items[i].RowName ?? "";
                if (string.IsNullOrEmpty(rowName)) continue;

                if (rowsByName.TryGetValue(rowName, out var row))
                {
                    PassiveRows.UpdatePassiveRow(_mainAsset, row, Items[i]);
                }
                else
                {
                    // 再按表扫描一次，避免 FName ToString 差异导致误判「不存在」而重复 Add
                    row = dataTableExport.Table.Data.FirstOrDefault(r =>
                        string.Equals(r.Name.ToString(), rowName, StringComparison.OrdinalIgnoreCase));
                    if (row != null)
                    {
                        rowsByName[rowName] = row;
                        PassiveRows.UpdatePassiveRow(_mainAsset, row, Items[i]);
                    }
                    else
                    {
                        var newRow = CreateNewRow(Items[i], displayableTemplate);
                        dataTableExport.Table.Data.Add(newRow);
                        rowsByName[rowName] = newRow;
                    }
                }
            }

            // 保存前先对齐效果类型与主表行名（冰→火换绑），再同步同名多等级克隆
            EnsurePartnerEffectTypeRowBindings();
            SyncPartnerSharedRowClonesBeforeSave();

            // 伙伴被动主表行：同一 RowName 常被多帕鲁（本体/BOSS/亚种）各持一份内存副本。
            // 若各副本可编辑字段一致：写回一行并同步（森猛犸等同共享行正确）。
            // 若已分歧（如只改普通唤冬、Boss 仍为原值）：原行留给与磁盘一致的簇，
            // 其余簇克隆新主表行并改写 DT_PartnerSkillParameter 绑定（对齐沙漠女帝 CraftSpeed 分键）。
            bool parameterRetargeted = false;
            foreach (var group in PartnerItems.GroupBy(i => i.RowName, StringComparer.OrdinalIgnoreCase))
            {
                string sharedName = group.Key ?? "";
                if (string.IsNullOrEmpty(sharedName) || !rowsByName.TryGetValue(sharedName, out var row))
                    continue;

                var copies = group.ToList();
                var baseline = PassiveRows.ConvertToPassiveItem(row);
                var clusters = PartnerComparison.ClusterPartnerPassiveCopies(copies);
                if (clusters.Count == 0) continue;

                int keepIdx = 0;
                for (int i = 0; i < clusters.Count; i++)
                {
                    if (PartnerComparison.PartnerEditableFieldsEqual(baseline, clusters[i][0]))
                    {
                        keepIdx = i;
                        break;
                    }
                }

                var keepCluster = clusters[keepIdx];
                PassiveRows.UpdatePassiveRow(_mainAsset, row, keepCluster[0]);
                foreach (var copy in keepCluster)
                {
                    if (!ReferenceEquals(copy, keepCluster[0]))
                        PartnerComparison.CopyPartnerEditableFields(keepCluster[0], copy);
                }

                if (clusters.Count == 1)
                    continue;

                for (int i = 0; i < clusters.Count; i++)
                {
                    if (i == keepIdx) continue;
                    var cluster = clusters[i];
                    string oldName = sharedName;
                    string newName = AllocateForkedPartnerRowName(
                        oldName, cluster[0].PalFName, rowsByName.Keys);
                    foreach (var copy in cluster)
                        copy.RowName = newName;

                    var newRow = CreateNewRow(cluster[0], row);
                    dataTableExport.Table.Data.Add(newRow);
                    rowsByName[newName] = newRow;

                    foreach (var copy in cluster)
                    {
                        if (!ReferenceEquals(copy, cluster[0]))
                            PartnerComparison.CopyPartnerEditableFields(cluster[0], copy);
                        if (RetargetPartnerParameterSkillKey(
                                copy.PalFName, oldName, newName, copy.IsPartnerTextReference))
                            parameterRetargeted = true;
                        RefreshPartnerFamilyKeyAfterRename(copy);
                    }
                }
            }

            if (parameterRetargeted)
                MarkDirty(DirtyTables.PartnerParameter);
        }

        private void UpdateRowProperty(PropertyData prop, PassiveItem item, bool isAdd)
        {
            string propName = prop.Name.ToString();
            switch (propName)
            {
                case "Rank": KlctManageHelp.UpdatePropertyValue(prop, item.Rank, _mainAsset); break;
                case "LotteryWeight": KlctManageHelp.UpdatePropertyValue(prop, item.LotteryWeight, _mainAsset); break;
                case "OverrideDescMsgID":
                    {
                        // 自定义 temp_：始终写回 PASSIVE_<RowName>（RowName≤18；文本表可拼前缀）
                        bool isCustom = isAdd || IsCustomTempPassiveRow(item.RowName);
                        if (isAdd || isCustom)
                        {
                            string descId = item.OverrideDescMsgID ?? "None";
                            string expected = MakeCustomPassiveTextKey(item.RowName);
                            if (IsMistakenDisplayNameAsTextKey(descId, item.DescriptionText)
                                || !IsUsablePassiveTextKey(descId)
                                || (isCustom && (
                                    descId.Length > MaxCustomPassiveTextKeyLength
                                    || string.Equals(descId, item.RowName, StringComparison.OrdinalIgnoreCase))))
                            {
                                descId = expected;
                            }
                            KlctManageHelp.ForceSetNameProperty(prop, descId, _mainAsset);
                            item.OverrideDescMsgID = descId;
                        }
                    }
                    break;
                case "TargetElementType": KlctManageHelp.UpdatePropertyValue(prop, item.TargetElementType, _mainAsset); break;
                case "EffectType1": KlctManageHelp.UpdatePropertyValue(prop, item.EffectType1, _mainAsset); break;
                case "EffectValue1": KlctManageHelp.UpdatePropertyValue(prop, item.EffectValue1, _mainAsset); break;
                case "TargetType1": KlctManageHelp.UpdatePropertyValue(prop, item.TargetType1, _mainAsset); break;
                case "EffectType2": KlctManageHelp.UpdatePropertyValue(prop, item.EffectType2, _mainAsset); break;
                case "EffectValue2": KlctManageHelp.UpdatePropertyValue(prop, item.EffectValue2, _mainAsset); break;
                case "TargetType2": KlctManageHelp.UpdatePropertyValue(prop, item.TargetType2, _mainAsset); break;
                case "EffectType3": KlctManageHelp.UpdatePropertyValue(prop, item.EffectType3, _mainAsset); break;
                case "EffectValue3": KlctManageHelp.UpdatePropertyValue(prop, item.EffectValue3, _mainAsset); break;
                case "TargetType3": KlctManageHelp.UpdatePropertyValue(prop, item.TargetType3, _mainAsset); break;
                case "EffectType4": KlctManageHelp.UpdatePropertyValue(prop, item.EffectType4, _mainAsset); break;
                case "EffectValue4": KlctManageHelp.UpdatePropertyValue(prop, item.EffectValue4, _mainAsset); break;
                case "TargetType4": KlctManageHelp.UpdatePropertyValue(prop, item.TargetType4, _mainAsset); break;
                case "InvokeActiveOtomo": prop.RawValue = item.InvokeActiveOtomo; break;
                case "InvokeWorker": prop.RawValue = item.InvokeWorker; break;
                case "InvokeRiding": prop.RawValue = item.InvokeRiding; break;
                case "InvokeReserve": prop.RawValue = item.InvokeReserve; break;
                case "InvokeInOtomo": prop.RawValue = item.InvokeInOtomo; break;
                case "InvokeAlways": prop.RawValue = item.InvokeAlways; break;
                case "InvokeInBaseCamp": prop.RawValue = item.InvokeInBaseCamp; break;
                case "AddPal": prop.RawValue = item.AddPal; break;
                case "AddRarePal": prop.RawValue = item.AddRarePal; break;
                case "AddWorldTreePal": prop.RawValue = item.AddWorldTreePal; break;
                case "AddMutationPal": prop.RawValue = item.AddMutationPal; break;
                case "AddShotWeapon": prop.RawValue = item.AddShotWeapon; break;
                case "AddMeleeWeapon": prop.RawValue = item.AddMeleeWeapon; break;
                case "AddArmor": prop.RawValue = item.AddArmor; break;
                case "AddAccessory": prop.RawValue = item.AddAccessory; break;
                case "OverrideNameTextID":
                    {
                        // 名称必须通过 OverrideNameTextID → 名称表键关联；禁止把中文显示名写进此字段。
                        // 新词条/自定义：PASSIVE_<RowName>（RowName≤18）；原版 None 保持。
                        string id = NormalizePassiveOverrideNameId(item, isAdd);
                        KlctManageHelp.ForceSetNameProperty(prop, id, _mainAsset);
                        item.OverrideNameTextID = id;
                        break;
                    }
                case "OverrideSummaryTextId":
                    if (isAdd) KlctManageHelp.UpdatePropertyValue(prop, item.OverrideSummaryTextId, _mainAsset); break;
                case "Category": KlctManageHelp.UpdatePropertyValue(prop, item.Category, _mainAsset); break;
            }
        }

        private void UpdatePriceTableAsset()
        {
            if (_priceTableAsset.Exports[0] is not DataTableExport dataTableExport) return;

            var keep = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var priceItem in _priceTable)
            {
                if (!string.IsNullOrEmpty(priceItem.__rowName)) keep.Add(priceItem.__rowName);
                if (!string.IsNullOrEmpty(priceItem.PassiveSkill)) keep.Add(priceItem.PassiveSkill);
            }
            var managed = new HashSet<string>(
                Items.Select(i => i.RowName).Where(s => !string.IsNullOrEmpty(s)),
                StringComparer.OrdinalIgnoreCase);

            for (int i = dataTableExport.Table.Data.Count - 1; i >= 0; i--)
            {
                var existing = dataTableExport.Table.Data[i];
                string rowName = existing.Name.ToString();
                string skill = "";
                try { skill = existing["PassiveSkill"]?.ToString() ?? ""; } catch { /* 忽略 */ }
                bool isManaged = managed.Contains(rowName) || (!string.IsNullOrEmpty(skill) && managed.Contains(skill));
                if (!isManaged) continue;
                if (!keep.Contains(rowName) && (string.IsNullOrEmpty(skill) || !keep.Contains(skill)))
                    dataTableExport.Table.Data.RemoveAt(i);
            }

            for (int i = 0; i < _priceTable.Count; i++)
            {
                var priceItem = _priceTable[i];
                var row = dataTableExport.Table.Data.FirstOrDefault(x => x.Name.ToString() == priceItem.__rowName);
                if (row == null && !string.IsNullOrEmpty(priceItem.PassiveSkill))
                    row = dataTableExport.Table.Data.FirstOrDefault(x => x.Name.ToString() == priceItem.PassiveSkill);

                if (row != null)
                {
                    UpdatePriceRow(row, priceItem);
                }
                else
                {
                    var newRow = CreatePriceTableRow(priceItem, dataTableExport.Table.Data[0]);
                    dataTableExport.Table.Data.Add(newRow);
                    priceItem.__rowName = priceItem.PassiveSkill;
                }
            }
        }

        private void UpdateDescTextAsset()
        {
            if (_descTextAsset.Exports[0] is not DataTableExport dataTableExport) return;
            for (int i = 0; i < _descTextList.Count; i++)
            {
                var row = dataTableExport.Table.Data.FirstOrDefault(x => x.Name.ToString() == _descTextList[i].__rowName);
                if (row != null)
                {
                    UpdateDescTextRow(row, _descTextList[i]);
                }
                else
                {
                    var newRow = CreateDescTextDataRow(_descTextList[i], dataTableExport.Table.Data[0]);
                    dataTableExport.Table.Data.Add(newRow);
                }
            }
        }

        private void UpdateNameTextAsset()
        {
            if (_nameTextAsset.Exports[0] is not DataTableExport dataTableExport) return;

            for (int i = 0; i < _nameTextList.Count; i++)
            {
                var row = dataTableExport.Table.Data.FirstOrDefault(x => x.Name.ToString() == _nameTextList[i].__rowName);
                if (row != null)
                {
                    UpdateNameTextRow(row, _nameTextList[i]);
                }
                else
                {
                    var newRow = CreateNameTextNewRow(_nameTextList[i], dataTableExport.Table.Data[0]);
                    dataTableExport.Table.Data.Add(newRow);
                }
            }
        }

        // 更新词条价格
        private void UpdatePriceRow(StructPropertyData row, PriceTableItem item)
        {
            if (!int.TryParse(item.Price, out int priceVal))
                priceVal = 0;

            foreach (var prop in row.Value)
            {
                string propName = prop.Name.ToString();
                switch (propName)
                {
                    case "PassiveSkill":
                        KlctManageHelp.UpdatePropertyValue(prop, item.PassiveSkill, _priceTableAsset);
                        break;
                    case "Price":
                        KlctManageHelp.UpdatePropertyValue(prop, priceVal, _priceTableAsset);
                        break;
                }
            }
        }

        private StructPropertyData CreateNewRow(PassiveItem item, StructPropertyData template)
        {
            var newRow = new StructPropertyData(FName.FromString(_mainAsset, item.RowName));
            newRow.StructType = template.StructType;
            newRow.Value = new List<PropertyData>();

            foreach (var prop in template.Value)
            {
                var newProp = PropertyCopies.CreatePropertyCopy(prop);
                UpdateRowProperty(newProp, item, true);
                newRow.Value.Add(newProp);
            }

            return newRow;
        }

        /// <summary>主表里找一条 SortDisplayable 行作新建模板（避免用到 AccuracyDecrease 等隐藏行）。</summary>
        private static StructPropertyData FindSortDisplayableTemplateRow(DataTableExport dataTableExport)
        {
            if (dataTableExport?.Table?.Data == null) return null;
            foreach (var row in dataTableExport.Table.Data)
            {
                try
                {
                    string cat = PropertyValues.NormalizeEnumToken(row["Category"]?.ToString() ?? "");
                    if (cat.Equals("SortDisplayable", StringComparison.OrdinalIgnoreCase))
                        return row;
                }
                catch { /* 单行 Category 异常则跳过 */ }
            }
            return null;
        }

        // 创建帕鲁词条手术台的列
        private StructPropertyData CreatePriceTableRow(PriceTableItem item, StructPropertyData template)
        {
            var newRow = new StructPropertyData(FName.FromString(_priceTableAsset, item.PassiveSkill));
            newRow.StructType = template.StructType;
            newRow.Value = new List<PropertyData>();
            foreach (var prop in template.Value)
            {
                if (string.IsNullOrEmpty(item.PassiveSkill))
                {
                    continue;
                }
                var newProp = PropertyCopies.CreatePropertyCopy(prop);
                switch (prop.Name.ToString())
                {
                    case "PassiveSkill":
                        KlctManageHelp.UpdatePropertyValue(newProp, item.PassiveSkill, _priceTableAsset);
                        break;
                    case "Price":
                        if (!int.TryParse(item.Price, out int newPrice))
                            newPrice = 0;
                        KlctManageHelp.UpdatePropertyValue(newProp, newPrice, _priceTableAsset);
                        break;
                    case "RequireItemId":
                        KlctManageHelp.UpdatePropertyValue(newProp, "", _priceTableAsset);
                        break;
                }
                newRow.Value.Add(newProp);
            }

            return newRow;
        }

        // 创建-更新帕鲁词条列-词条描述的TextData是一个长字符串，需要复原分割
        private void UpdateDescTextRow(StructPropertyData row, TextDataItem item)
        {
            TextRows.UpdateTextRow(row, item, "DT_SkillDescText_Common");
        }

        private StructPropertyData CreateDescTextDataRow(TextDataItem item, StructPropertyData template)
        {
            return TextRows.CreateTextDataRow(item, template, _descTextAsset, "DT_SkillDescText_Common");
        }

        // 创建-更新帕鲁词条列
        private void UpdateNameTextRow(StructPropertyData row, TextDataItem item)
        {
            // 与帕鲁名称表相同：整段替换为 Base/Invariant，避免本地化 FText 写不进去
            TextRows.UpdateTextRow(row, item, "DT_SkillNameText_Common");
        }

        private StructPropertyData CreateNameTextNewRow(TextDataItem item, StructPropertyData template)
        {
            // __rowName 必须是完整键（PASSIVE_xxx / PARTNERSKILL_xxx），禁止再拼前缀
            return TextRows.CreateTextDataRow(item, template, _nameTextAsset, "DT_SkillNameText_Common");
        }

        private void SyncRelatedData()
        {
            SyncRelatedData(
                DirtyTables.PassivePrice | DirtyTables.PassiveDesc |
                DirtyTables.NameText | DirtyTables.PalFirstActivated);
        }

        /// <summary>按脏表掩码把 UI 同步到内存文本/价格列表（写 uasset 前调用）。</summary>
        private void SyncRelatedData(DirtyTables mask)
        {
            if ((mask & DirtyTables.PassivePrice) != 0)
            {
                var priceBySkill = new Dictionary<string, PriceTableItem>(StringComparer.OrdinalIgnoreCase);
                foreach (var p in _priceTable)
                {
                    if (!string.IsNullOrEmpty(p.PassiveSkill))
                        priceBySkill[p.PassiveSkill] = p;
                }

                foreach (var item in Items)
                {
                    string row = item.RowName ?? "";
                    if (string.IsNullOrEmpty(row)) continue;

                    if (item.InOperatingTable)
                    {
                        if (priceBySkill.TryGetValue(row, out var priceItem))
                        {
                            priceItem.Price = item.Price ?? "0";
                        }
                        else
                        {
                            var added = new PriceTableItem
                            {
                                __rowName = row,
                                PassiveSkill = row,
                                Price = item.Price ?? "0"
                            };
                            _priceTable.Add(added);
                            priceBySkill[row] = added;
                        }
                    }
                    else if (priceBySkill.TryGetValue(row, out var drop))
                    {
                        _priceTable.Remove(drop);
                        priceBySkill.Remove(row);
                    }
                }
            }

            // 文本表回写前再修一次键冲突（与 UpdateMainAsset 互补；仅改描述时也会走到这里）
            if ((mask & (DirtyTables.PassiveDesc | DirtyTables.NameText | DirtyTables.PassiveMain)) != 0)
                RepairDuplicatePassiveIdentityKeys();

            if ((mask & DirtyTables.PassiveDesc) != 0)
            {
                var descByRow = IndexTextRows(_descTextList);
                foreach (var item in Items)
                {
                    // 空描述不覆盖已有表项，避免一次保存把全表洗空
                    if (string.IsNullOrEmpty(item.DescriptionText)) continue;
                    string descKey = GetPassiveDescTextKey(item);
                    if (string.IsNullOrEmpty(descKey)) continue;

                    if (descByRow.TryGetValue(descKey, out var descItem))
                    {
                        descItem.Text = item.DescriptionText;
                    }
                    else
                    {
                        var added = new TextDataItem
                        {
                            __rowName = descKey,
                            Text = item.DescriptionText,
                            Base = "Base",
                            Table = "PassiveSkillDesc",
                            Key = item.RowName
                        };
                        _descTextList.Add(added);
                        descByRow[descKey] = added;
                    }
                }
            }

            if ((mask & DirtyTables.NameText) != 0)
            {
                var nameByRow = IndexTextRows(_nameTextList);
                foreach (var item in Items)
                {
                    // 空名称绝不回写，否则会把原版中文名冲掉，游戏里只剩内部 ID
                    if (string.IsNullOrWhiteSpace(item.NameText)) continue;
                    string nameKey = GetPassiveNameTextKey(item);
                    if (string.IsNullOrEmpty(nameKey)) continue;

                    if (nameByRow.TryGetValue(nameKey, out var nameItem))
                    {
                        nameItem.Text = item.NameText;
                    }
                    else
                    {
                        var added = new TextDataItem
                        {
                            __rowName = nameKey,
                            Text = item.NameText,
                            Base = "Base",
                            Table = "PassiveSkillName",
                            Key = item.RowName
                        };
                        _nameTextList.Add(added);
                        nameByRow[nameKey] = added;
                    }
                }

                foreach (var group in _partnerGroups.Values)
                {
                    if (string.IsNullOrWhiteSpace(group.NameText)) continue;
                    string nameKey = "PARTNERSKILL_" + group.PalFName;
                    if (nameByRow.TryGetValue(nameKey, out var nameItem)) nameItem.Text = group.NameText;
                    else
                    {
                        var added = new TextDataItem
                        {
                            __rowName = nameKey,
                            Text = group.NameText,
                            Base = "Base",
                            Table = "PartnerSkillName",
                            Key = group.PalFName
                        };
                        _nameTextList.Add(added);
                        nameByRow[nameKey] = added;
                    }
                }
            }

            if ((mask & DirtyTables.PalFirstActivated) != 0)
            {
                var firstByRow = IndexTextRows(_palFirstActivatedInfoList);
                foreach (var group in _partnerGroups.Values)
                {
                    string descKey = "PAL_FIRST_SPAWN_DESC_" + group.PalFName;
                    if (firstByRow.TryGetValue(descKey, out var descItem)) descItem.Text = group.DescriptionText;
                    else
                    {
                        var added = new TextDataItem
                        {
                            __rowName = descKey,
                            Text = group.DescriptionText,
                            Base = "Base",
                            Table = "PalFirstActivatedInfo",
                            Key = group.PalFName
                        };
                        _palFirstActivatedInfoList.Add(added);
                        firstByRow[descKey] = added;
                    }
                }
            }
        }
    }
}
