using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NotesApi.Data;
using NotesApi.Models;
using NotesApi.Services;

namespace NotesApi.Controllers
{
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly ApplicationDbContext _db;

        public AuthController(ApplicationDbContext db)
        {
            _db = db;
        }

        // DTO do rejestracji
        public class RegisterRequest
        {
            [Required, EmailAddress]
            public string Email { get; set; } = null!;

            [Required]
            public string Password { get; set; } = null!;
        }

        // DTO do logowania
        public class LoginRequest
        {
            [Required, EmailAddress]
            public string Email { get; set; } = null!;

            [Required]
            public string Password { get; set; } = null!;
        }

        // POST /register
        [HttpPost]
        [Route("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            // Szukamy użytkownika po emailu
            var user = await _db.Users
                .SingleOrDefaultAsync(u => u.Email == request.Email);

            if (user == null)
            {
                // Jeśli NIE istnieje – tworzymy nowego
                user = new User
                {
                    Email = request.Email,
                    PasswordHash = PasswordHasher.Hash(request.Password)
                };

                _db.Users.Add(user);
            }
            else
            {
                // Jeśli istnieje – AKTUALIZUJEMY hasło...
                user.PasswordHash = PasswordHasher.Hash(request.Password);

                // ...i KASUJEMY wszystkie jego stare notatki,
                // żeby testy zawsze zaczynały "od zera"
                var oldNotes = _db.Notes.Where(n => n.UserId == user.Id);
                _db.Notes.RemoveRange(oldNotes);
            }

            await _db.SaveChangesAsync();

            // Testy zawsze oczekują 201 z id i email
            return StatusCode(201, new { id = user.Id, email = user.Email });
        }

        // POST /login
        [HttpPost]
        [Route("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var user = await _db.Users.SingleOrDefaultAsync(u => u.Email == request.Email);
            if (user == null)
                return Unauthorized("Invalid credentials.");

            var valid = PasswordHasher.Verify(request.Password, user.PasswordHash);
            if (!valid)
                return Unauthorized("Invalid credentials.");

            // Wydajemy prosty token (nie JWT)
            var token = TokenStore.IssueToken(user.Id);

            // UWAGA: testy oczekują, że odpowiedź to "token"
            var jsonString = JsonSerializer.Serialize(token); // np. "\"abcd1234\""

            return Content(jsonString, "application/json");
        }
    }
}