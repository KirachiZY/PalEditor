using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace PalEditor
{
    public class WazaItem : INotifyPropertyChanged
    {
        private int _power;
        private int _minRange;
        private int _maxRange;
        private double _coolTime;
        private int _effectValue1;
        private int _effectValue2;
        public string RowName;
        public string NameText { get; set; }
        public string WazaType { get; set; }
        public string Element { get; set; }

        public int Power
        {
            get => _power;
            set { _power = value; OnPropertyChanged(); }
        }

        public string CameraShake { get; set; }

        public int MinRange
        {
            get => _minRange;
            set { _minRange = value; OnPropertyChanged(); }
        }

        public int MaxRange
        {
            get => _maxRange;
            set { _maxRange = value; OnPropertyChanged(); }
        }

        public double CoolTime
        {
            get => _coolTime;
            set { _coolTime = value; OnPropertyChanged(); }
        }

        public string EffectType1 { get; set; }

        public int EffectValue1
        {
            get => _effectValue1;
            set { _effectValue1 = value; OnPropertyChanged(); }
        }

        public string EffectType2 { get; set; }

        public int EffectValue2
        {
            get => _effectValue2;
            set { _effectValue2 = value; OnPropertyChanged(); }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
