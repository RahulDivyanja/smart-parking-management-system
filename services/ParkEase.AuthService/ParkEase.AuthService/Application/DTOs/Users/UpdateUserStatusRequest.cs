using System.ComponentModel.DataAnnotations;

namespace ParkEase.AuthService.Application.DTOs.Users;

public class UpdateUserStatusRequest
{
    [Required]
    public bool IsActive { get; set; }
}
