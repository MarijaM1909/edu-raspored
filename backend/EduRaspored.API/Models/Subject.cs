using System.ComponentModel.DataAnnotations;

namespace EduRaspored.API.Models;

public class Subject
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? Code { get; set; }

    [MaxLength(300)]
    public string? Description { get; set; }

    public List<Reservation> Reservations { get; set; } = [];
}
