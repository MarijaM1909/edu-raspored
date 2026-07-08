using System.Security.Claims;
using EduRaspored.API.Data;
using EduRaspored.API.DTOs;
using EduRaspored.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduRaspored.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "admin")]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _db;

    public UsersController(AppDbContext db)
    {
        _db = db;
    }

    // GET /api/users
    [HttpGet]
    public async Task<ActionResult<List<UserDto>>> GetAll()
    {
        var users = await _db.Users
            .OrderBy(u => u.LastName)
            .ThenBy(u => u.FirstName)
            .Select(u => new UserDto
            {
                Id = u.Id,
                FirstName = u.FirstName,
                LastName = u.LastName,
                Email = u.Email,
                Role = u.Role
            })
            .ToListAsync();

        return Ok(users);
    }

    // POST /api/users
    [HttpPost]
    public async Task<ActionResult<UserDto>> Create(CreateUserDto dto)
    {
        if (await _db.Users.AnyAsync(u => u.Email == dto.Email))
        {
            return BadRequest(new { message = "Korisnik s ovim emailom već postoji." });
        }

        var validRoles = new[] { "predavac", "admin" };
        if (!validRoles.Contains(dto.Role))
        {
            return BadRequest(new { message = "Nevažeća uloga." });
        }

        var user = new User
        {
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            Email = dto.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            Role = dto.Role,
            CreatedAt = DateTime.UtcNow
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        return Ok(new UserDto
        {
            Id = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email,
            Role = user.Role
        });
    }

    // PUT /api/users/{id}/role
    [HttpPut("{id}/role")]
    public async Task<ActionResult> ChangeRole(int id, ChangeRoleDto dto)
    {
        var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (id == currentUserId)
        {
            return BadRequest(new { message = "Ne možete promijeniti vlastitu ulogu." });
        }

        var user = await _db.Users.FindAsync(id);
        if (user == null)
            return NotFound();

        var validRoles = new[] { "predavac", "admin" };
        if (!validRoles.Contains(dto.Role))
        {
            return BadRequest(new { message = "Nevažeća uloga." });
        }

        user.Role = dto.Role;
        await _db.SaveChangesAsync();

        return Ok(new UserDto
        {
            Id = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email,
            Role = user.Role
        });
    }

    // DELETE /api/users/{id}
    [HttpDelete("{id}")]
    public async Task<ActionResult> Delete(int id)
    {
        var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (id == currentUserId)
        {
            return BadRequest(new { message = "Ne možete obrisati vlastiti račun." });
        }

        var user = await _db.Users.FindAsync(id);
        if (user == null)
            return NotFound();

        // Check if user has active reservations
        var hasReservations = await _db.Reservations
            .AnyAsync(r => r.UserId == id && r.Status != "cancelled");
        if (hasReservations)
        {
            return BadRequest(new { message = "Korisnik ima aktivne rezervacije. Prvo ih otkažite." });
        }

        _db.Users.Remove(user);
        await _db.SaveChangesAsync();

        return NoContent();
    }
}
