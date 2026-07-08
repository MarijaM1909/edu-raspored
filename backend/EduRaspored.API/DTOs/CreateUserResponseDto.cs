namespace EduRaspored.API.DTOs;

public class CreateUserResponseDto
{
    public UserDto User { get; set; } = null!;
    public string InitialPassword { get; set; } = string.Empty;
}
