


using event_ticket.Models.Entities;

namespace event_ticket.Repositories
{
    public interface IUserRepository
    {
        Task<UserAccount?> GetUserByUserNameAsync(string userName);
        Task<UserAccount?> GetUserByIdAsync(int id); 
        Task<int> RegisterUserAsync(string userName, string password, string email);
        Task<UserAccount?> LoginAsync(string userName, string password);
        Task<UserAccount?> GetUserByPendingEmailAsync(string pendingEmail);
        Task<bool> UpdatePendingEmailAsync(int userId, string newEmail, string emailChangeToken);
        Task<bool> ConfirmEmailChangeAsync(int userId, string token);
        Task<bool> UpdateUserAsync(UserAccount userAccount);
        Task<List<UserAccount>> GetAllUsersAsync();
        Task<bool> LockUserAsync(int userId);
        Task<bool> UnlockUserAsync(int userId);
        Task<bool> DeleteUserAsync(int userId);
    }
}
