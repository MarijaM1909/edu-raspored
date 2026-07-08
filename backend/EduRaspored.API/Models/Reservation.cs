using System.ComponentModel.DataAnnotations;

namespace EduRaspored.API.Models;

public class Reservation
{
    public int Id { get; set; }

    [Required]
    public int ClassroomId { get; set; }

    [Required]
    public int UserId { get; set; }

    public int? SubjectId { get; set; }

    [Required]
    public DateOnly Date { get; set; }

    [Required]
    public TimeOnly StartTime { get; set; }

    [Required]
    public TimeOnly EndTime { get; set; }

    [Required]
    [MaxLength(300)]
    public string Purpose { get; set; } = string.Empty;

    [MaxLength(20)]
    public string Status { get; set; } = "active"; // "active" or "cancelled"

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public Classroom Classroom { get; set; } = null!;
    public User User { get; set; } = null!;
    public Subject? Subject { get; set; }
}
