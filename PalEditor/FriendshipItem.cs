using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PalEditor
{
    /// <summary>
    /// 亲密度（点数）编辑模型（DT_FriendshipRankTable 单行）。
    /// RowName 为键（固定不可编辑）；可编辑项：
    /// FriendshipRank（亲密度等级）、RequiredPoint（达到该等级所需的点数）。
    /// 支持整行增 / 删 / 改。
    /// </summary>
    public class FriendshipItem : INotifyPropertyChanged
    {
        // 键（固定不可编辑）
        public string RowName { get; set; }

        private string _friendshipRank = "0";
        public string FriendshipRank
        {
            get => _friendshipRank;
            set => Set(ref _friendshipRank, value);
        }

        private string _requiredPoint = "0";
        public string RequiredPoint
        {
            get => _requiredPoint;
            set => Set(ref _requiredPoint, value);
        }

        public string DisplayText => $"等级 {FriendshipRank}（{RowName}）";

        protected bool Set<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
        {
            if (Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
