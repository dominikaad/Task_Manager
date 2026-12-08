using System;

namespace TaskFlow.Models
{
    // Событие в календаре.
    public class CalendarEvent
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
        public string Description { get;
            set;
        } = "";
        public DateTime StartDateTime { get;
            set;
        } = DateTime.Now;
        public DateTime EndDateTime { get;
            set;
        } = DateTime.Now.AddHours(1);
        public string Location { get;
            set;
        } = "";
        public int? CategoryId { get;
            set;
        }
        public string Color { get;
            set;
        } = "#0EA5E9";
        public DateTime? ReminderAt { get;
            set;
        }
    }
}
