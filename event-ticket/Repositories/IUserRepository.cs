

using event_ticket.Models.Entities;

namespace event_ticket.Repositories
{
    public interface IUserRepository
    {
        Task<UserAccount?> GetUserByUserNameAsync(string userName);
        Task<UserAccount?> LoginAsync(string userName, string password);
        Task<int> RegisterUserAsync(string username, string password);

    }
}
