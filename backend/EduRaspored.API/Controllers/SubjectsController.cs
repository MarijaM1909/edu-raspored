using EduRaspored.API.Data;
using EduRaspored.API.DTOs;
using EduRaspored.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduRaspored.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SubjectsController : ControllerBase
{
    private readonly AppDbContext _db;

    public SubjectsController(AppDbContext db)
    {
        _db = db;
    }

    // GET /api/subjects
    [HttpGet]
    public async Task<ActionResult<List<Subject>>> GetAll()
    {
        var subjects = await _db.Subjects.OrderBy(s => s.Name).ToListAsync();
        return Ok(subjects);
    }

    // GET /api/subjects/5
    [HttpGet("{id}")]
    public async Task<ActionResult<Subject>> GetById(int id)
    {
        var subject = await _db.Subjects.FindAsync(id);

        if (subject == null)
            return NotFound("Predmet nije pronađen.");

        return Ok(subject);
    }

    // POST /api/subjects (admin only)
    [Authorize(Roles = "admin")]
    [HttpPost]
    public async Task<ActionResult<Subject>> Create(SubjectDto dto)
    {
        var subject = new Subject
        {
            Name = dto.Name,
            Code = dto.Code,
            Description = dto.Description
        };

        _db.Subjects.Add(subject);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = subject.Id }, subject);
    }

    // PUT /api/subjects/5 (admin only)
    [Authorize(Roles = "admin")]
    [HttpPut("{id}")]
    public async Task<ActionResult<Subject>> Update(int id, SubjectDto dto)
    {
        var subject = await _db.Subjects.FindAsync(id);

        if (subject == null)
            return NotFound("Predmet nije pronađen.");

        subject.Name = dto.Name;
        subject.Code = dto.Code;
        subject.Description = dto.Description;

        await _db.SaveChangesAsync();

        return Ok(subject);
    }

    // DELETE /api/subjects/5 (admin only)
    [Authorize(Roles = "admin")]
    [HttpDelete("{id}")]
    public async Task<ActionResult> Delete(int id)
    {
        var subject = await _db.Subjects.FindAsync(id);

        if (subject == null)
            return NotFound("Predmet nije pronađen.");

        _db.Subjects.Remove(subject);
        await _db.SaveChangesAsync();

        return NoContent();
    }
}
