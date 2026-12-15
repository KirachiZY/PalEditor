using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PalEditor
{
    public class ArenaSoloNPCItem : INotifyPropertyChanged
    {
        public string RowName { get; set; }
        public string ArenaRank { get; set; }
        public string NPCID { get; set; }
        public string UniqueNPCID { get; set; }

        private int _level;
        public int Level
        {
            get => _level;
            set { _level = value; OnPropertyChanged(); }
        }

        private int _talentLevel;
        public int TalentLevel
        {
            get => _talentLevel;
            set { _talentLevel = value; OnPropertyChanged(); }
        }

        private int _rank;
        public int Rank
        {
            get => _rank;
            set { _rank = value; OnPropertyChanged(); }
        }

        public List<StatusRankItem> StatusRank { get; set; } = new List<StatusRankItem>();

        private ObservableCollection<OtomoItem> _otomoList;
        public ObservableCollection<OtomoItem> OtomoList
        {
            get => _otomoList;
            set { _otomoList = value; OnPropertyChanged(); }
        }

        private OtomoItem _selectedOtomo;
        public OtomoItem SelectedOtomo
        {
            get => _selectedOtomo;
            set { _selectedOtomo = value; OnPropertyChanged(); }
        }

        public ICommand AddOtomoCommand { get; private set; }
        public ICommand RemoveOtomoCommand { get; private set; }

        public ArenaSoloNPCItem()
        {
            OtomoList = new ObservableCollection<OtomoItem>();
            AddOtomoCommand = new RelayCommand(AddOtomo);
            RemoveOtomoCommand = new RelayCommand<OtomoItem>(RemoveOtomo);
        }

        private void AddOtomo()
        {
            var newOtomo = new OtomoItem
            {
                PalId = "NewPal",
                Level = 1,
                TalentLevel = 1,
                Rank = 1,
                FriendshipRank = 1,
                IsAlwaysPicked = false,
                PassiveSkill = new List<string>(),
                StatusRank = new List<StatusRankItem>()
            };
            OtomoList.Add(newOtomo);
        }

        private void RemoveOtomo(OtomoItem otomo)
        {
            if (otomo != null && OtomoList.Contains(otomo))
            {
                OtomoList.Remove(otomo);
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class StatusRankItem : INotifyPropertyChanged
    {
        private string _operationName;
        public string OperationName
        {
            get => _operationName;
            set { _operationName = value; OnPropertyChanged(); }
        }

        private int _rank;
        public int Rank
        {
            get => _rank;
            set { _rank = value; OnPropertyChanged(); }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class OtomoItem : INotifyPropertyChanged
    {
        private string _palId;
        public string PalId
        {
            get => _palId;
            set { _palId = value; OnPropertyChanged(); }
        }

        private int _level;
        public int Level
        {
            get => _level;
            set { _level = value; OnPropertyChanged(); }
        }

        private int _talentLevel;
        public int TalentLevel
        {
            get => _talentLevel;
            set { _talentLevel = value; OnPropertyChanged(); }
        }

        private int _rank;
        public int Rank
        {
            get => _rank;
            set { _rank = value; OnPropertyChanged(); }
        }

        public List<StatusRankItem> StatusRank { get; set; } = new List<StatusRankItem>();

        private ObservableCollection<string> _wazaList;
        public ObservableCollection<string> WazaList
        {
            get => _wazaList;
            set { _wazaList = value; OnPropertyChanged(); }
        }

        private string _newWaza;
        public string NewWaza
        {
            get => _newWaza;
            set { _newWaza = value; OnPropertyChanged(); }
        }

        public ICommand AddWazaCommand { get; private set; }
        public ICommand RemoveWazaCommand { get; private set; }

        private string _selectedWaza;
        public string SelectedWaza
        {
            get => _selectedWaza;
            set { _selectedWaza = value; OnPropertyChanged(); }
        }

        private List<string> _passiveSkill;
        public List<string> PassiveSkill
        {
            get => _passiveSkill;
            set { _passiveSkill = value; OnPropertyChanged(); }
        }

        private int _friendshipRank;
        public int FriendshipRank
        {
            get => _friendshipRank;
            set { _friendshipRank = value; OnPropertyChanged(); }
        }

        private bool _isAlwaysPicked;
        public bool IsAlwaysPicked
        {
            get => _isAlwaysPicked;
            set { _isAlwaysPicked = value; OnPropertyChanged(); }
        }

        public OtomoItem()
        {
            WazaList = new ObservableCollection<string>();
            AddWazaCommand = new RelayCommand(AddWaza);
            RemoveWazaCommand = new RelayCommand<string>(RemoveWaza); // 修改为接受参数
        }

        private void AddWaza()
        {
            if (!string.IsNullOrEmpty(NewWaza))
            {
                WazaList.Add(NewWaza);
                NewWaza = string.Empty;
            }
        }

        private void RemoveWaza(string wazaToRemove)
        {
            if (!string.IsNullOrEmpty(wazaToRemove) && WazaList.Contains(wazaToRemove))
            {
                WazaList.Remove(wazaToRemove);
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
