using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NotesApi.Data;
using NotesApi.Models;
using NotesApi.Services;

namespace NotesApi.Controllers
{
    [ApiController]
    [Route("notes")]
    public class NotesController : ControllerBase
    {
        private readonly ApplicationDbContext _db;

        public NotesController(ApplicationDbContext db)
        {
            _db = db;
        }

        // pobranie userId z nagłówka Authorization
        private int? TryGetUserId()
        {
            var authHeader = Request.Headers["Authorization"].FirstOrDefault();
            return TokenStore.GetUserIdFromHeader(authHeader);
        }

        public class NoteDto
        {
            [Required]
            public string Content { get; set; } = null!;
        }

        public class NoteResponse
        {
            public int Id { get; set; }
            public string Content { get; set; } = null!;
        }

        // GET /notes
        [HttpGet]
        public async Task<IActionResult> GetNotes()
        {
            var userId = TryGetUserId();
            if (userId == null)
                return Unauthorized(); // 401

            var notes = await _db.Notes
                .Where(n => n.UserId == userId.Value)
                .Select(n => new NoteResponse { Id = n.Id, Content = n.Content })
                .ToListAsync();

            return Ok(notes); // 200
        }

        // POST /notes
        [HttpPost]
        public async Task<IActionResult> CreateNote([FromBody] NoteDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = TryGetUserId();
            if (userId == null)
                return Unauthorized();

            var note = new Note
            {
                Content = dto.Content,
                UserId = userId.Value
            };

            _db.Notes.Add(note);
            await _db.SaveChangesAsync();

            var response = new NoteResponse { Id = note.Id, Content = note.Content };
            return StatusCode(201, response); // 201
        }

        // PUT /notes/{id}
        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateNote(int id, [FromBody] NoteDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = TryGetUserId();
            if (userId == null)
                return Unauthorized(); // brak tokena -> 401

            var note = await _db.Notes.SingleOrDefaultAsync(n => n.Id == id);
            if (note == null)
                return NotFound(); // 404 gdy brak notatki

            if (note.UserId != userId.Value)
                return StatusCode(403); // cudza notatka -> 403 (tak chcą testy)

            note.Content = dto.Content;
            await _db.SaveChangesAsync();

            // testy oczekują 204 NoContent
            return NoContent();
        }

        // DELETE /notes/{id}
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteNote(int id)
        {
            var userId = TryGetUserId();
            if (userId == null)
                return Unauthorized(); // brak tokena -> 401

            var note = await _db.Notes.SingleOrDefaultAsync(n => n.Id == id);
            if (note == null)
                return NotFound();

            if (note.UserId != userId.Value)
                return StatusCode(403); // cudza notatka -> 403

            _db.Notes.Remove(note);
            await _db.SaveChangesAsync();

            return NoContent(); // 204
        }
    }
}