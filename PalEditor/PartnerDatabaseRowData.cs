using System.ComponentModel;
using System.Runtime.CompilerServices;
using PalEditor.Util;

namespace PalEditor
{
    /// <summary>
    /// DT_PartnerSkill（PalPartnerSkillDatabaseRow）可编辑视图。
    /// 含技能槽基础冷却、单次执行消耗、持续闲置消耗等；与 DT_PartnerSkillParameter.ActiveSkill 的三个 bool 无关。
    /// 浮点字段以字符串持有，避免 TextBox↔float 的体感噪声与输入中间态被截断。
    /// </summary>
    public class PartnerDatabaseRowData : INotifyPropertyChanged
    {
        public string RowName { get; set; } = string.Empty;
        public string DevName { get; set; } = string.Empty;

        private string _effectTime = "0";
        public string EffectTime
        {
            get => _effectTime;
            set { if (_effectTime == value) return; _effectTime = value ?? "0"; OnPropertyChanged(); }
        }

        private string _coolDownTime = "0";
        public string CoolDownTime
        {
            get => _coolDownTime;
            set { if (_coolDownTime == value) return; _coolDownTime = value ?? "0"; OnPropertyChanged(); }
        }

        private string _execCost = "0";
        /// <summary>单次执行消耗（翠叶鼠出击射击等按次扣能量）。</summary>
        public string ExecCost
        {
            get => _execCost;
            set { if (_execCost == value) return; _execCost = value ?? "0"; OnPropertyChanged(); }
        }

        private string _idleCost = "0";
        /// <summary>持续消耗；配合 Parameter 里「激活后缓慢消耗」每帧扣。</summary>
        public string IdleCost
        {
            get => _idleCost;
            set { if (_idleCost == value) return; _idleCost = value ?? "0"; OnPropertyChanged(); }
        }

        private bool _canThrowPal;
        public bool CanThrowPal
        {
            get => _canThrowPal;
            set { if (_canThrowPal == value) return; _canThrowPal = value; OnPropertyChanged(); }
        }

        private bool _canChangeWeapon;
        public bool CanChangeWeapon
        {
            get => _canChangeWeapon;
            set { if (_canChangeWeapon == value) return; _canChangeWeapon = value; OnPropertyChanged(); }
        }

        private bool _isToggleKey;
        public bool IsToggleKey
        {
            get => _isToggleKey;
            set { if (_isToggleKey == value) return; _isToggleKey = value; OnPropertyChanged(); }
        }

        private string _triggerType = "None";
        public string TriggerType
        {
            get => _triggerType;
            set
            {
                string v = value ?? "None";
                if (_triggerType == v) return;
                _triggerType = v;
                OnPropertyChanged();
            }
        }

        /// <summary>写回 uasset 时解析；非法输入按 0。</summary>
        public float ParseEffectTime() => PartnerFloatText.ParseOrDefault(_effectTime);
        public float ParseCoolDownTime() => PartnerFloatText.ParseOrDefault(_coolDownTime);
        public float ParseExecCost() => PartnerFloatText.ParseOrDefault(_execCost);
        public float ParseIdleCost() => PartnerFloatText.ParseOrDefault(_idleCost);

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
