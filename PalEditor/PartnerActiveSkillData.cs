using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using PalEditor.Util;

namespace PalEditor
{
    /// <summary>
    /// DT_PartnerSkillParameter.ActiveSkill（PalPassivePartnerSkillActiveSkillParameters）可编辑视图。
    /// 主数值 / 冷却覆盖 / 效果时长覆盖按伙伴技能等级 1..5 存储。
    /// UI 绑定为字符串，内部 List&lt;float&gt; 在可解析时同步，写回 uasset 用 float 列表。
    /// </summary>
    public class PartnerActiveSkillData : INotifyPropertyChanged
    {
        public const int RankCount = 5;

        public string SkillName { get; set; } = string.Empty;
        public string WazaID { get; set; } = string.Empty;

        /// <summary>编辑器备注标签（如 威力 / 技の倍率），对应 ActiveSkill_MainValue_Overview_EditorOnly。</summary>
        public string OverviewLabel { get; set; } = string.Empty;

        private bool _idleCostDecreaseEveryFrame;
        public bool IdleCostDecreaseEveryFrame
        {
            get => _idleCostDecreaseEveryFrame;
            set { if (_idleCostDecreaseEveryFrame == value) return; _idleCostDecreaseEveryFrame = value; OnPropertyChanged(); }
        }

        private bool _isExecSkillContinuation;
        public bool IsExecSkillContinuation
        {
            get => _isExecSkillContinuation;
            set { if (_isExecSkillContinuation == value) return; _isExecSkillContinuation = value; OnPropertyChanged(); }
        }

        private bool _isOneShotRideAction;
        public bool IsOneShotRideAction
        {
            get => _isOneShotRideAction;
            set { if (_isOneShotRideAction == value) return; _isOneShotRideAction = value; OnPropertyChanged(); }
        }

        public bool IsRidingActiveSkillNotWeapon { get; set; }
        public bool IsToggleRidingActiveSkillNotWeapon { get; set; }
        public string RidingNotWeaponCondition { get; set; } = "None";

        /// <summary>ActiveSkill_MainValueByRank（长度 0 或 5）。</summary>
        public List<float> MainValueByRank { get; set; } = new List<float>();

        /// <summary>ActiveSkill_OverWriteCoolTimeByRank。空 = 使用 DT_PartnerSkill.CoolDownTime。</summary>
        public List<float> CoolTimeByRank { get; set; } = new List<float>();

        /// <summary>ActiveSkill_OverWriteEffectTimeByRank。空 = 使用 DT_PartnerSkill.EffectTime。</summary>
        public List<float> EffectTimeByRank { get; set; } = new List<float>();

        private readonly string[] _mainEdit = new string[RankCount];
        private readonly string[] _coolEdit = new string[RankCount];
        private readonly string[] _effectEdit = new string[RankCount];

        public bool HasMainValues => MainValueByRank != null && MainValueByRank.Count > 0;
        public bool HasCoolTimes => CoolTimeByRank != null && CoolTimeByRank.Count > 0;
        public bool HasEffectTimes => EffectTimeByRank != null && EffectTimeByRank.Count > 0;

        /// <summary>是否启用等级冷却覆盖；关闭时保存为空数组，回退到 DT_PartnerSkill.CoolDownTime。</summary>
        public bool UseCoolTimeOverride
        {
            get => HasCoolTimes;
            set
            {
                if (value == HasCoolTimes) return;
                if (value)
                    EnsureRankList(CoolTimeByRank, seed: 0f);
                else
                    CoolTimeByRank.Clear();
                NotifyRankListChanged("Cool");
                OnPropertyChanged();
                OnPropertyChanged(nameof(HasCoolTimes));
            }
        }

        /// <summary>是否启用等级效果时长覆盖。</summary>
        public bool UseEffectTimeOverride
        {
            get => HasEffectTimes;
            set
            {
                if (value == HasEffectTimes) return;
                if (value)
                    EnsureRankList(EffectTimeByRank, seed: 0f);
                else
                    EffectTimeByRank.Clear();
                NotifyRankListChanged("Effect");
                OnPropertyChanged();
                OnPropertyChanged(nameof(HasEffectTimes));
            }
        }

        public bool HasMeaningfulSkillName =>
            !string.IsNullOrWhiteSpace(SkillName)
            && !SkillName.Equals("None", StringComparison.OrdinalIgnoreCase)
            && !SkillName.Equals("Unknown", StringComparison.OrdinalIgnoreCase);

        /// <summary>是否值得在 UI 中展示/编辑。</summary>
        public bool HasData =>
            HasMeaningfulSkillName || HasMainValues || HasCoolTimes || HasEffectTimes;

        public string DisplaySkillLabel
        {
            get
            {
                if (HasMeaningfulSkillName) return SkillName;
                if (HasData) return "Unknown";
                return string.Empty;
            }
        }

        public float GetMain(int rank1Based) => GetAt(MainValueByRank, rank1Based);
        public float GetCool(int rank1Based) => GetAt(CoolTimeByRank, rank1Based);
        public float GetEffect(int rank1Based) => GetAt(EffectTimeByRank, rank1Based);

        public void SetMain(int rank1Based, float value) => SetAt(MainValueByRank, rank1Based, value, "Main");
        public void SetCool(int rank1Based, float value) => SetAt(CoolTimeByRank, rank1Based, value, "Cool");
        public void SetEffect(int rank1Based, float value) => SetAt(EffectTimeByRank, rank1Based, value, "Effect");

        // XAML 直接绑定 Lv1..Lv5（字符串）
        public string MainLv1 { get => GetLvText(_mainEdit, MainValueByRank, 1); set => SetLvText(_mainEdit, MainValueByRank, 1, value, "Main"); }
        public string MainLv2 { get => GetLvText(_mainEdit, MainValueByRank, 2); set => SetLvText(_mainEdit, MainValueByRank, 2, value, "Main"); }
        public string MainLv3 { get => GetLvText(_mainEdit, MainValueByRank, 3); set => SetLvText(_mainEdit, MainValueByRank, 3, value, "Main"); }
        public string MainLv4 { get => GetLvText(_mainEdit, MainValueByRank, 4); set => SetLvText(_mainEdit, MainValueByRank, 4, value, "Main"); }
        public string MainLv5 { get => GetLvText(_mainEdit, MainValueByRank, 5); set => SetLvText(_mainEdit, MainValueByRank, 5, value, "Main"); }

        public string CoolLv1 { get => GetLvText(_coolEdit, CoolTimeByRank, 1); set => SetLvText(_coolEdit, CoolTimeByRank, 1, value, "Cool"); }
        public string CoolLv2 { get => GetLvText(_coolEdit, CoolTimeByRank, 2); set => SetLvText(_coolEdit, CoolTimeByRank, 2, value, "Cool"); }
        public string CoolLv3 { get => GetLvText(_coolEdit, CoolTimeByRank, 3); set => SetLvText(_coolEdit, CoolTimeByRank, 3, value, "Cool"); }
        public string CoolLv4 { get => GetLvText(_coolEdit, CoolTimeByRank, 4); set => SetLvText(_coolEdit, CoolTimeByRank, 4, value, "Cool"); }
        public string CoolLv5 { get => GetLvText(_coolEdit, CoolTimeByRank, 5); set => SetLvText(_coolEdit, CoolTimeByRank, 5, value, "Cool"); }

        public string EffectLv1 { get => GetLvText(_effectEdit, EffectTimeByRank, 1); set => SetLvText(_effectEdit, EffectTimeByRank, 1, value, "Effect"); }
        public string EffectLv2 { get => GetLvText(_effectEdit, EffectTimeByRank, 2); set => SetLvText(_effectEdit, EffectTimeByRank, 2, value, "Effect"); }
        public string EffectLv3 { get => GetLvText(_effectEdit, EffectTimeByRank, 3); set => SetLvText(_effectEdit, EffectTimeByRank, 3, value, "Effect"); }
        public string EffectLv4 { get => GetLvText(_effectEdit, EffectTimeByRank, 4); set => SetLvText(_effectEdit, EffectTimeByRank, 4, value, "Effect"); }
        public string EffectLv5 { get => GetLvText(_effectEdit, EffectTimeByRank, 5); set => SetLvText(_effectEdit, EffectTimeByRank, 5, value, "Effect"); }

        /// <summary>用基础值填满 Lv1-5 覆盖数组（启用覆盖时调用）。</summary>
        public void SeedCoolTimesFromBase(float baseCoolDown)
        {
            FillRankList(CoolTimeByRank, baseCoolDown);
            NotifyRankListChanged("Cool");
            OnPropertyChanged(nameof(UseCoolTimeOverride));
            OnPropertyChanged(nameof(HasCoolTimes));
        }

        public void SeedEffectTimesFromBase(float baseEffect)
        {
            FillRankList(EffectTimeByRank, baseEffect);
            NotifyRankListChanged("Effect");
            OnPropertyChanged(nameof(UseEffectTimeOverride));
            OnPropertyChanged(nameof(HasEffectTimes));
        }

        private static float GetAt(List<float> list, int rank1Based)
        {
            int i = rank1Based - 1;
            if (list == null || i < 0 || i >= list.Count) return 0f;
            return list[i];
        }

        private void SetAt(List<float> list, int rank1Based, float value, string kind)
        {
            int i = rank1Based - 1;
            if (list == null || i < 0) return;
            if (i >= list.Count)
                return;
            if (list[i] == value) return;
            list[i] = value;
            if (i < RankCount)
            {
                string[] edits = EditsFor(kind);
                if (edits != null) edits[i] = null;
            }
            OnPropertyChanged($"{kind}Lv{rank1Based}");
        }

        private static string GetLvText(string[] edits, List<float> list, int rank1Based)
        {
            int i = rank1Based - 1;
            if (i >= 0 && i < edits.Length && edits[i] != null)
                return edits[i];
            return PartnerFloatText.Format(GetAt(list, rank1Based));
        }

        private void SetLvText(string[] edits, List<float> list, int rank1Based, string value, string kind)
        {
            int i = rank1Based - 1;
            if (i < 0 || i >= edits.Length) return;
            value ??= string.Empty;
            if (edits[i] == value) return;
            edits[i] = value;
            if (PartnerFloatText.TryParse(value, out float f) && list != null && i < list.Count)
                list[i] = f;
            OnPropertyChanged($"{kind}Lv{rank1Based}");
        }

        private string[] EditsFor(string kind) => kind switch
        {
            "Main" => _mainEdit,
            "Cool" => _coolEdit,
            "Effect" => _effectEdit,
            _ => null
        };

        private static void EnsureRankList(List<float> list, float seed)
        {
            if (list == null) return;
            if (list.Count == 0)
                FillRankList(list, seed);
            else
            {
                while (list.Count < RankCount) list.Add(seed);
                while (list.Count > RankCount) list.RemoveAt(list.Count - 1);
            }
        }

        private static void FillRankList(List<float> list, float seed)
        {
            if (list == null) return;
            list.Clear();
            for (int i = 0; i < RankCount; i++)
                list.Add(seed);
        }

        private void NotifyRankListChanged(string kind)
        {
            var edits = EditsFor(kind);
            if (edits != null)
                Array.Clear(edits, 0, edits.Length);
            for (int i = 1; i <= RankCount; i++)
                OnPropertyChanged($"{kind}Lv{i}");
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
