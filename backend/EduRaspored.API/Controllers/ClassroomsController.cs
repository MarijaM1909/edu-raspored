using EduRaspored.API.Data;
using EduRaspored.API.DTOs;
using EduRaspored.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduRaspored.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ClassroomsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ClassroomsController(AppDbContext db)
    {
        _db = db;
    }

    // GET /api/classrooms?minCapacity=30
    [HttpGet]
    public async Task<ActionResult<List<Classroom>>> GetAll(
        [FromQuery] int? minCapacity)
    {
        var query = _db.Classrooms.AsQueryable();

        if (minCapacity.HasValue)
            query = query.Where(c => c.Capacity >= minCapacity.Value);

        var classrooms = await query.OrderBy(c => c.Name).ToListAsync();
        return Ok(classrooms);
    }

    // GET /api/classrooms/5
    [HttpGet("{id}")]
    public async Task<ActionResult<Classroom>> GetById(int id)
    {
        var classroom = await _db.Classrooms.FindAsync(id);

        if (classroom == null)
            return NotFound("Ucionica nije pronadena.");

        return Ok(classroom);
    }

    // POST /api/classrooms (admin only)
    [Authorize(Roles = "admin")]
    [HttpPost]
    public async Task<ActionResult<Classroom>> Create(ClassroomDto dto)
    {
        var classroom = new Classroom
        {
            Name = dto.Name,
            Capacity = dto.Capacity,
            Description = dto.Description
        };

        _db.Classrooms.Add(classroom);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = classroom.Id }, classroom);
    }

    // PUT /api/classrooms/5 (admin only)
    [Authorize(Roles = "admin")]
    [HttpPut("{id}")]
    public async Task<ActionResult<Classroom>> Update(int id, ClassroomDto dto)
    {
        var classroom = await _db.Classrooms.FindAsync(id);

        if (classroom == null)
            return NotFound("Ucionica nije pronadena.");

        classroom.Name = dto.Name;
        classroom.Capacity = dto.Capacity;
        classroom.Description = dto.Description;

        await _db.SaveChangesAsync();

        return Ok(classroom);
    }

    // DELETE /api/classrooms/5 (admin only)
    [Authorize(Roles = "admin")]
    [HttpDelete("{id}")]
    public async Task<ActionResult> Delete(int id)
    {
        var classroom = await _db.Classrooms.FindAsync(id);

        if (classroom == null)
            return NotFound("Ucionica nije pronadena.");

        // Check if there are active reservations
        var hasActiveReservations = await _db.Reservations
            .AnyAsync(r => r.ClassroomId == id && r.Status == "active");

        if (hasActiveReservations)
            return BadRequest("Ne moze se obrisati ucionica koja ima aktivne rezervacije.");

        _db.Classrooms.Remove(classroom);
        await _db.SaveChangesAsync();

        return NoContent();
    }
}
