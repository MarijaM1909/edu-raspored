using System.ComponentModel.DataAnnotations;

namespace EduRaspored.API.DTOs;

public class SubjectDto
{
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? Code { get; set; }

    [MaxLength(300)]
    public string? Description { get; set; }
}
