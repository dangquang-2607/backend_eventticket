using event_ticket.Models.Entities;
using System;
using System.ComponentModel.DataAnnotations;

namespace event_ticket.Models.Entities
{
    public class UserAccount
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Tên người dùng là bắt buộc.")]
        public string UserName { get; set; } = default!;

        [Required(ErrorMessage = "Email là bắt buộc.")]
        [EmailAddress(ErrorMessage = "Địa chỉ email không hợp lệ.")]
        public string Email { get; set; } = default!;

        [Required(ErrorMessage = "PasswordHash là bắt buộc.")]
        public string PasswordHash { get; set; } = default!;

        [Required(ErrorMessage = "Salt là bắt buộc.")]
        public string Salt { get; set; } = default!;

        [Required(ErrorMessage = "Vai trò là bắt buộc.")]
        public string Role { get; set; } = "User";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<Event>? CreatedEvents { get; set; }

        public string? PendingEmail { get; set; }
        public string? EmailChangeToken { get; set; }

        public bool IsLocked { get; set; } = false;

        public DateTime? LockedAt { get; set; }

        public bool IsProtected { get; set; } = false;

        public DateTime? LastLoginDate { get; set; }
    }

}