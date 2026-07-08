using System.ComponentModel.DataAnnotations;

namespace EduRaspored.API.DTOs;

public class ReservationDto
{
    [Required]
    public int ClassroomId { get; set; }

    [Required]
    public DateOnly Date { get; set; }

    [Required]
    public TimeOnly StartTime { get; set; }

    [Required]
    public TimeOnly EndTime { get; set; }

    // Napomena je neobavezna
    [MaxLength(300)]
    public string? Purpose { get; set; }

    [Required]
    public int? SubjectId { get; set; }
}
