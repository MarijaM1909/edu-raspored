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
public class ReservationsController : ControllerBase
{
    private readonly AppDbContext _db;

    // Rezervacije se spremaju kao lokalno (Europe/Zagreb) vrijeme, pa "sada" racunamo u toj zoni
    private static readonly TimeZoneInfo LocalZone = ResolveLocalZone();

    public ReservationsController(AppDbContext db)
    {
        _db = db;
    }

    private static TimeZoneInfo ResolveLocalZone()
    {
        foreach (var id in new[] { "Europe/Zagreb", "Central European Standard Time" })
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
        }
        return TimeZoneInfo.Utc;
    }

    // GET /api/reservations?classroomId=1&date=2024-03-15&dateFrom=2024-03-11&dateTo=2024-03-15
    [HttpGet]
    public async Task<ActionResult<List<Reservation>>> GetAll(
        [FromQuery] int? classroomId,
        [FromQuery] DateOnly? date,
        [FromQuery] DateOnly? dateFrom,
        [FromQuery] DateOnly? dateTo)
    {
        var query = _db.Reservations
            .Include(r => r.Classroom)
            .Include(r => r.User)
            .Include(r => r.Subject)
            .AsQueryable();

        if (classroomId.HasValue)
            query = query.Where(r => r.ClassroomId == classroomId.Value);

        if (date.HasValue)
            query = query.Where(r => r.Date == date.Value);

        if (dateFrom.HasValue)
            query = query.Where(r => r.Date >= dateFrom.Value);

        if (dateTo.HasValue)
            query = query.Where(r => r.Date <= dateTo.Value);

        // Prikazi samo aktivne rezervacije (otkazane se skrivaju)
        query = query.Where(r => r.Status == "active");

        var reservations = await query
            .OrderBy(r => r.Date)
            .ThenBy(r => r.StartTime)
            .ToListAsync();

        return Ok(reservations);
    }

    // GET /api/reservations/my
    [Authorize]
    [HttpGet("my")]
    public async Task<ActionResult<List<Reservation>>> GetMyReservations()
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var reservations = await _db.Reservations
            .Include(r => r.Classroom)
            .Include(r => r.Subject)
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.Date)
            .ThenBy(r => r.StartTime)
            .ToListAsync();

        return Ok(reservations);
    }

    // GET /api/reservations/classroom/5?date=2024-03-15&dateFrom=...&dateTo=...
    [HttpGet("classroom/{classroomId}")]
    public async Task<ActionResult<List<Reservation>>> GetByClassroom(
        int classroomId,
        [FromQuery] DateOnly? date,
        [FromQuery] DateOnly? dateFrom,
        [FromQuery] DateOnly? dateTo)
    {
        var query = _db.Reservations
            .Include(r => r.User)
            .Include(r => r.Subject)
            .Where(r => r.ClassroomId == classroomId)
            .Where(r => r.Status == "active");

        if (date.HasValue)
            query = query.Where(r => r.Date == date.Value);

        if (dateFrom.HasValue)
            query = query.Where(r => r.Date >= dateFrom.Value);

        if (dateTo.HasValue)
            query = query.Where(r => r.Date <= dateTo.Value);

        var reservations = await query
            .OrderBy(r => r.Date)
            .ThenBy(r => r.StartTime)
            .ToListAsync();

        return Ok(reservations);
    }

    // POST /api/reservations
    [Authorize]
    [HttpPost]
    public async Task<ActionResult<Reservation>> Create(ReservationDto dto)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // Validate that end time is after start time
        if (dto.EndTime <= dto.StartTime)
            return BadRequest("Vrijeme zavrsetka mora biti nakon vremena pocetka.");

        // Check if classroom exists
        var classroom = await _db.Classrooms.FindAsync(dto.ClassroomId);
        if (classroom == null)
            return NotFound("Ucionica nije pronadena.");

        // Check for overlapping reservations (same classroom, same date, active only)
        var hasConflict = await _db.Reservations.AnyAsync(r =>
            r.ClassroomId == dto.ClassroomId &&
            r.Date == dto.Date &&
            r.Status == "active" &&
            r.StartTime < dto.EndTime &&
            r.EndTime > dto.StartTime);

        if (hasConflict)
            return Conflict("Ucionica je vec rezervirana u tom terminu.");

        // Validate subject if provided
        if (dto.SubjectId.HasValue)
        {
            var subjectExists = await _db.Subjects.AnyAsync(s => s.Id == dto.SubjectId.Value);
            if (!subjectExists)
                return NotFound("Predmet nije pronađen.");
        }

        var reservation = new Reservation
        {
            ClassroomId = dto.ClassroomId,
            UserId = userId,
            SubjectId = dto.SubjectId,
            Date = dto.Date,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime,
            Purpose = dto.Purpose ?? string.Empty,
            Status = "active",
            CreatedAt = DateTime.UtcNow
        };

        _db.Reservations.Add(reservation);
        await _db.SaveChangesAsync();

        // Load navigation properties for the response
        await _db.Entry(reservation).Reference(r => r.Classroom).LoadAsync();
        await _db.Entry(reservation).Reference(r => r.User).LoadAsync();
        if (reservation.SubjectId.HasValue)
            await _db.Entry(reservation).Reference(r => r.Subject).LoadAsync();

        return CreatedAtAction(nameof(GetAll), new { id = reservation.Id }, reservation);
    }

    // PUT /api/reservations/5 (uredi - vlasnik ili admin)
    [Authorize]
    [HttpPut("{id}")]
    public async Task<ActionResult<Reservation>> Update(int id, ReservationDto dto)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var userRole = User.FindFirstValue(ClaimTypes.Role);

        var reservation = await _db.Reservations.FindAsync(id);
        if (reservation == null)
            return NotFound("Rezervacija nije pronadena.");

        // Samo vlasnik ili admin
        if (reservation.UserId != userId && userRole != "admin")
            return Forbid();

        if (reservation.Status == "cancelled")
            return BadRequest("Otkazana rezervacija se ne moze uredivati.");

        // Rezervacija koja je vec zapocela (start je prosao) ne moze se uredivati
        var localNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, LocalZone);
        if (reservation.Date.ToDateTime(reservation.StartTime) <= localNow)
            return BadRequest("Rezervacija koja je vec zapocela ne moze se uredivati.");

        if (dto.EndTime <= dto.StartTime)
            return BadRequest("Vrijeme zavrsetka mora biti nakon vremena pocetka.");

        var classroom = await _db.Classrooms.FindAsync(dto.ClassroomId);
        if (classroom == null)
            return NotFound("Ucionica nije pronadena.");

        // Provjeri preklapanje (iskljuci samu sebe)
        var hasConflict = await _db.Reservations.AnyAsync(r =>
            r.Id != id &&
            r.ClassroomId == dto.ClassroomId &&
            r.Date == dto.Date &&
            r.Status == "active" &&
            r.StartTime < dto.EndTime &&
            r.EndTime > dto.StartTime);
        if (hasConflict)
            return Conflict("Ucionica je vec rezervirana u tom terminu.");

        if (dto.SubjectId.HasValue)
        {
            var subjectExists = await _db.Subjects.AnyAsync(s => s.Id == dto.SubjectId.Value);
            if (!subjectExists)
                return NotFound("Predmet nije pronađen.");
        }

        reservation.ClassroomId = dto.ClassroomId;
        reservation.Date = dto.Date;
        reservation.StartTime = dto.StartTime;
        reservation.EndTime = dto.EndTime;
        reservation.Purpose = dto.Purpose ?? string.Empty;
        reservation.SubjectId = dto.SubjectId;
        await _db.SaveChangesAsync();

        await _db.Entry(reservation).Reference(r => r.Classroom).LoadAsync();
        await _db.Entry(reservation).Reference(r => r.User).LoadAsync();
        if (reservation.SubjectId.HasValue)
            await _db.Entry(reservation).Reference(r => r.Subject).LoadAsync();

        return Ok(reservation);
    }

    // PUT /api/reservations/5/cancel
    [Authorize]
    [HttpPut("{id}/cancel")]
    public async Task<ActionResult<Reservation>> Cancel(int id)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var userRole = User.FindFirstValue(ClaimTypes.Role);

        var reservation = await _db.Reservations
            .Include(r => r.Classroom)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (reservation == null)
            return NotFound("Rezervacija nije pronadena.");

        // Only owner or admin can cancel
        if (reservation.UserId != userId && userRole != "admin")
            return Forbid();

        if (reservation.Status == "cancelled")
            return BadRequest("Rezervacija je vec otkazana.");

        // Rezervacija koja je vec zapocela (start je prosao) ne moze se otkazati
        var localNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, LocalZone);
        if (reservation.Date.ToDateTime(reservation.StartTime) <= localNow)
            return BadRequest("Rezervacija koja je vec zapocela ne moze se otkazati.");

        reservation.Status = "cancelled";
        await _db.SaveChangesAsync();

        return Ok(reservation);
    }

    // DELETE /api/reservations/5 (admin only)
    [Authorize(Roles = "admin")]
    [HttpDelete("{id}")]
    public async Task<ActionResult> Delete(int id)
    {
        var reservation = await _db.Reservations.FindAsync(id);

        if (reservation == null)
            return NotFound("Rezervacija nije pronadena.");

        _db.Reservations.Remove(reservation);
        await _db.SaveChangesAsync();

        return NoContent();
    }
}
