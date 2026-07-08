using System.ComponentModel.DataAnnotations;

namespace EduRaspored.API.DTOs;

public class ChangeRoleDto
{
    [Required]
    [MaxLength(20)]
    public string Role { get; set; } = string.Empty;
}
