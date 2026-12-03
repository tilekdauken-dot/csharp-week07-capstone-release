using System.ComponentModel.DataAnnotations;
using Campus.Web.Models;
using Campus.Web.Validation;

namespace Campus.Web.ViewModels;

public sealed class StudentForm
{
    [Required(ErrorMessage = "Атын енгізіңіз."), StringLength(80), Display(Name = "Аты")]
    public string FirstName { get; set; } = "";
    [Required(ErrorMessage = "Тегін енгізіңіз."), StringLength(80), Display(Name = "Тегі")]
    public string LastName { get; set; } = "";
    [Required(ErrorMessage = "Мамандықты енгізіңіз."), StringLength(120), Display(Name = "Мамандығы")]
    public string Specialty { get; set; } = "";
    [AvatarFile, Display(Name = "Профиль суреті")]
    public IFormFile? Avatar { get; set; }
    public Guid Revision { get; set; }
}

public sealed record StudentList(IReadOnlyList<Student> Students, string SearchString, int CurrentPage,
    int TotalPages, int TotalCount)
{
    public bool HasPreviousPage => CurrentPage > 1;
    public bool HasNextPage => CurrentPage < TotalPages;
}