using event_ticket.Models.DTOs.Users;
using event_ticket.Models.Entities;

namespace event_ticket.Repositories.Interfaces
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
        Task<(List<UserAccount> Users, int Total)> GetUsersPagedAsync(string? search, string? role, bool? isLocked, int page, int limit);
        Task<bool> IsUserNameExistsAsync(string userName);
        Task<bool> IsEmailExistsAsync(string email, int? excludeUserId = null);
        Task<int> CreateAdminUserAsync(string userName, string email, string password, string role);
        Task<bool> AdminUpdateUserAsync(int id, string? userName, string? email, string? role);
        Task<List<UserRegistrationHistoryDto>> GetUserRegistrationHistoryAsync(int userId);
        Task<(List<UserRegistrationHistoryDto> Items, int Total)> GetUserAttendedEventsPagedAsync(int userId, int page, int limit);
        Task<int> GetUserAttendedEventsCountAsync(int userId);
        Task<bool> LockUserAsync(int userId);
        Task<bool> UnlockUserAsync(int userId);
        Task<bool> DeleteUserAsync(int userId);
        Task<bool> UpdateLastLoginDateAsync(int userId);
    }
}
