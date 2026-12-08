using System;

namespace TaskFlow.Models
{
    // Уведомление, которое показывается пользователю.
    public class NotificationItem
    {
        public int Id { get;
            set;
        }
        public long UserId { get;
            set;
        }
        public string Title { get;
            set;
        } = "";
        public string Message { get;
            set;
        } = "";
        public DateTime CreatedAt { get;
            set;
        } = DateTime.Now;
        public bool IsRead { get;
            set;
        }
    }
}
