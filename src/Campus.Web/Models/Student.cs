using System.ComponentModel.DataAnnotations;

namespace Campus.Web.Models;

public sealed class Student
{
    public int Id { get; set; }
    [MaxLength(80)] public required string FirstName { get; set; }
    [MaxLength(80)] public required string LastName { get; set; }
    [MaxLength(120)] public required string Specialty { get; set; }
    public string? ProfileImagePath { get; set; }
    [ConcurrencyCheck] public Guid Revision { get; set; } = Guid.NewGuid();
}