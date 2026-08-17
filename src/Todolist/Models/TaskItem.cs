using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;

namespace Todolist.Models
{
    [DataContract]
    public class TaskItem : INotifyPropertyChanged
    {
        private bool _completed;
        private string _title;

        [DataMember] public Guid Id { get; set; } = Guid.NewGuid();

        [DataMember]
        public string Title
        {
            get => _title;
            set { _title = value; OnPropertyChanged(); }
        }

        /// <summary>所属日期（仅取日期部分）。</summary>
        [DataMember] public DateTime Date { get; set; } = DateTime.Today;

        /// <summary>类别名，每个类别对应一个导航页面。</summary>
        [DataMember] public string Category { get; set; } = "";

        /// <summary>标签列表，用于筛选。</summary>
        [DataMember] public List<string> Tags { get; set; } = new List<string>();

        /// <summary>自定义描述，参与搜索。</summary>
        [DataMember] public string Description { get; set; } = "";

        [DataMember]
        public bool Completed
        {
            get => _completed;
            set
            {
                if (_completed == value) return;
                _completed = value;
                CompletedAt = value ? DateTime.Now : (DateTime?)null;
                OnPropertyChanged();
            }
        }

        [DataMember] public DateTime? CompletedAt { get; set; }

        [DataMember] public DateTime CreatedAt { get; set; } = DateTime.Now;

        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
