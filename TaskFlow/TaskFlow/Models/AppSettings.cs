namespace TaskFlow.Models
{
    // Настройки приложения для конкретного пользователя.
    public class AppSettings
    {
        public int Id { get;
            set;
        } = 1;
        public string UserName { get;
            set;
        } = "Пользователь";
        public string Theme { get;
            set;
        } = "Светлая";
        public string DateFormat { get;
            set;
        } = "dd.MM.yyyy";
        public int DefaultReminderMinutes { get;
            set;
        } = 15;
    }
}
