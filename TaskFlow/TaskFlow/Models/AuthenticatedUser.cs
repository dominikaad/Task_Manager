namespace TaskFlow.Models
{
    // Данные пользователя, который вошёл в приложение.
    public class AuthenticatedUser
    {
        public long Id { get;
            set;
        }
        public string Username { get;
            set;
        } = "";
        public bool IsFirstAccount { get;
            set;
        }
    }
}
