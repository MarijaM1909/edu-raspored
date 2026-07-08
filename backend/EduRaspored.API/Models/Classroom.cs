using System.ComponentModel.DataAnnotations;

namespace EduRaspored.API.Models;

public class Classroom
{
    public int Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string Name { get; set; } = string.Empty; // e.g. "A101"

    [Required]
    public int Capacity { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }

    // Navigation property
    public List<Reservation> Reservations { get; set; } = new();
}
