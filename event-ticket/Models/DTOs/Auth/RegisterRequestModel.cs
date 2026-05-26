using System.ComponentModel.DataAnnotations;

namespace event_ticket.Models.DTOs.Auth
{
    public class RegisterRequestModel
    {
        [Required(ErrorMessage = "Tên người dùng là bắt buộc.")]
        public string UserName { get; set; } = default!;

        [Required(ErrorMessage = "Mật khẩu là bắt buộc.")]
        public string Password { get; set; } = default!;

        [Required(ErrorMessage = "Email là bắt buộc.")]
        [EmailAddress(ErrorMessage = "Địa chỉ email không hợp lệ.")]
        public string Email { get; set; } = default!;
    }
}
