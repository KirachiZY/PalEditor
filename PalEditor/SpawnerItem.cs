using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PalEditor
{
    public class SpawnerItem : INotifyPropertyChanged
    {
        // 固定（不可编辑，用于查找）
        public string RowName { get; set; }          // 分布区域（行名/键）
        private string _spawnerName = "";
        public string SpawnerName
        {
            get => _spawnerName;
            set => Set(ref _spawnerName, value);
        }

        // 可编辑
        private string _spawnerType = "";
        public string SpawnerType
        {
            get => _spawnerType;
            set => Set(ref _spawnerType, value);
        }

        private string _weight = "";
        public string Weight
        {
            get => _weight;
            set => Set(ref _weight, value);
        }

        private string _onlyTime = "";
        public string OnlyTime
        {
            get => _onlyTime;
            set => Set(ref _onlyTime, value);
        }

        private bool _bIsAllowRandomizer;
        public bool bIsAllowRandomizer
        {
            get => _bIsAllowRandomizer;
            set => Set(ref _bIsAllowRandomizer, value);
        }

        private bool _bHasWorldTreeAura;
        public bool bHasWorldTreeAura
        {
            get => _bHasWorldTreeAura;
            set => Set(ref _bHasWorldTreeAura, value);
        }

        // 3 个刷新单位
        private string _pal_1 = "";
        public string Pal_1 { get => _pal_1; set => Set(ref _pal_1, value); }
        private string _pal_2 = "";
        public string Pal_2 { get => _pal_2; set => Set(ref _pal_2, value); }
        private string _pal_3 = "";
        public string Pal_3 { get => _pal_3; set => Set(ref _pal_3, value); }

        private string _npc_1 = "";
        public string NPC_1 { get => _npc_1; set => Set(ref _npc_1, value); }
        private string _npc_2 = "";
        public string NPC_2 { get => _npc_2; set => Set(ref _npc_2, value); }
        private string _npc_3 = "";
        public string NPC_3 { get => _npc_3; set => Set(ref _npc_3, value); }

        private string _lvMin_1 = "";
        public string LvMin_1 { get => _lvMin_1; set => Set(ref _lvMin_1, value); }
        private string _lvMax_1 = "";
        public string LvMax_1 { get => _lvMax_1; set => Set(ref _lvMax_1, value); }
        private string _lvMin_2 = "";
        public string LvMin_2 { get => _lvMin_2; set => Set(ref _lvMin_2, value); }
        private string _lvMax_2 = "";
        public string LvMax_2 { get => _lvMax_2; set => Set(ref _lvMax_2, value); }
        private string _lvMin_3 = "";
        public string LvMin_3 { get => _lvMin_3; set => Set(ref _lvMin_3, value); }
        private string _lvMax_3 = "";
        public string LvMax_3 { get => _lvMax_3; set => Set(ref _lvMax_3, value); }

        private string _numMin_1 = "";
        public string NumMin_1 { get => _numMin_1; set => Set(ref _numMin_1, value); }
        private string _numMax_1 = "";
        public string NumMax_1 { get => _numMax_1; set => Set(ref _numMax_1, value); }
        private string _numMin_2 = "";
        public string NumMin_2 { get => _numMin_2; set => Set(ref _numMin_2, value); }
        private string _numMax_2 = "";
        public string NumMax_2 { get => _numMax_2; set => Set(ref _numMax_2, value); }
        private string _numMin_3 = "";
        public string NumMin_3 { get => _numMin_3; set => Set(ref _numMin_3, value); }
        private string _numMax_3 = "";
        public string NumMax_3 { get => _numMax_3; set => Set(ref _numMax_3, value); }

        public string DisplayText => $"{SpawnerName} ({RowName})";

        protected bool Set<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
        {
            if (Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
