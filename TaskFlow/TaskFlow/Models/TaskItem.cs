using System;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations.Schema;

namespace TaskFlow.Models
{
    // Основная модель задачи.
    // INotifyPropertyChanged нужен, чтобы интерфейс обновлялся при изменении задачи.
    public class TaskItem : INotifyPropertyChanged
    {
        private string _title = "";
        private string _description = "";
        private string _priority = "Средний";
        private string _status = "Новая";
        private DateTime _createdAt = DateTime.Now;
        private DateTime? _deadline;
        private DateTime? _startDate;
        private int? _categoryId;
        private DateTime? _reminderAt;

        public int Id { get;
            set;
        }
        public long UserId { get;
            set;
        }

        public string Title
        {
            get { return _title;
            }
            set { _title = value;
                OnPropertyChanged("Title");
            }
        }

        public string Description
        {
            get { return _description;
            }
            set { _description = value;
                OnPropertyChanged("Description");
            }
        }

        public string Priority
        {
            get { return _priority;
            }
            set { _priority = value;
                OnPropertyChanged("Priority");
            }
        }

        public string Status
        {
            get { return _status;
            }
            set
            {
                _status = value;
                OnPropertyChanged("Status");
                OnPropertyChanged("IsCompleted");
                OnPropertyChanged("IsOverdue");
                OnPropertyChanged("DeadlineStatusText");
            }
        }

        public DateTime CreatedAt
        {
            get { return _createdAt;
            }
            set { _createdAt = value;
                OnPropertyChanged("CreatedAt");
            }
        }

        public DateTime? Deadline
        {
            get { return _deadline;
            }
            set
            {
                _deadline = value;
                OnPropertyChanged("Deadline");
                OnPropertyChanged("IsOverdue");
                OnPropertyChanged("DeadlineText");
                OnPropertyChanged("DeadlineStatusText");
            }
        }

        public DateTime? StartDate
        {
            get { return _startDate;
            }
            set { _startDate = value;
                OnPropertyChanged("StartDate");
            }
        }

        public int? CategoryId
        {
            get { return _categoryId;
            }
            set { _categoryId = value;
                OnPropertyChanged("CategoryId");
            }
        }

        public DateTime? ReminderAt
        {
            get { return _reminderAt;
            }
            set { _reminderAt = value;
                OnPropertyChanged("ReminderAt");
            }
        }

        [NotMapped]
        public bool IsCompleted
        {
            get { return Status == "Выполнена";
            }
            set
            {
                if (value)
                Status = "Выполнена";
                else
                Status = "В процессе";
            }
        }

        [NotMapped]
        public bool IsOverdue
        {
            get
            {
                return Deadline.HasValue
                && Deadline.Value.Date < DateTime.Today
                && !IsCompleted
                && Status != "Отменена";
            }
        }

        [NotMapped]
        public string StatusText
        {
            get { return Status;
            }
        }

        [NotMapped]
        public string DeadlineText
        {
            get
            {
                if (Deadline.HasValue)
                return Deadline.Value.ToString("dd.MM.yyyy");
                return "Без срока";
            }
        }

        [NotMapped]
        public string DeadlineStatusText
        {
            get
            {
                if (IsCompleted)
                return "Выполнена";
                if (IsOverdue)
                return "Просрочена";
                if (Deadline.HasValue)
                return "Срок: " + Deadline.Value.ToString("dd.MM.yyyy");
                return "Без срока";
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged(string propertyName)
        {
            if (PropertyChanged != null)
            PropertyChanged(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
