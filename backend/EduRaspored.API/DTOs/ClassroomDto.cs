using System.ComponentModel.DataAnnotations;

namespace EduRaspored.API.DTOs;

public class ClassroomDto
{
    [Required]
    public string Name { get; set; } = string.Empty;

    [Required]
    public int Capacity { get; set; }

    public string? Description { get; set; }
}
