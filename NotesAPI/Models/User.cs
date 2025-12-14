namespace NotesApi.Models;

public class User
{
    public int Id { get; set; }
    public string Email { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;

    public ICollection<Note> Notes { get; set; } = new List<Note>();
}