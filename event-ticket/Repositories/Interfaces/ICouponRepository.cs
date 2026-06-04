using System.Collections.Generic;
using System.Threading.Tasks;
using event_ticket.Models.Entities;

namespace event_ticket.Repositories.Interfaces
{
    public interface ICouponRepository
    {
        Task<Coupon?> GetByCodeAsync(string code);
        Task<bool> IncrementUsageCountAsync(int couponId);
        Task<IEnumerable<Coupon>> GetAllAsync();
        Task<Coupon?> GetByIdAsync(int id);
        Task<int> CreateAsync(Coupon coupon);
        Task<bool> UpdateAsync(Coupon coupon);
        Task<bool> DeleteAsync(int id);
    }
}
