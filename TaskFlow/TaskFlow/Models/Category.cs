namespace TaskFlow.Models
{
    // Категория, к которой можно отнести задачу или событие.
    public class Category
    {
        public int Id { get;
            set;
        }
        public long UserId { get;
            set;
        }
        public string Name { get;
            set;
        } = "";
        public string Color { get;
            set;
        } = "#6366F1";
    }
}
