using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace EduRaspored.API.Models;

public class User
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [JsonIgnore]
    public string PasswordHash { get; set; } = string.Empty;

    [MaxLength(20)]
    public string Role { get; set; } = "predavac"; // "admin" or "predavac"

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
