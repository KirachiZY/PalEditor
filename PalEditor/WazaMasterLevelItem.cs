using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PalEditor
{
    public class WazaMasterLevelItem : INotifyPropertyChanged
    {
        public string RowName { get; set; }

        private string _palId;
        public string PalId
        {
            get => _palId;
            set { _palId = value; OnPropertyChanged(); }
        }

        private string _wazaId;
        public string WazaID
        {
            get => _wazaId;
            set { _wazaId = value; OnPropertyChanged(); }
        }

        private string _level;
        public string Level
        {
            get => _level;
            set { _level = value; OnPropertyChanged(); }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
