using System.ComponentModel.DataAnnotations;

namespace Campus.Web.ViewModels;

public sealed class RegisterViewModel
{
    [Required(ErrorMessage = "Атыңызды енгізіңіз.")]
    [StringLength(60, MinimumLength = 2, ErrorMessage = "Аты 2-60 таңба болуы керек.")]
    [Display(Name = "Аты")]
    public string FirstName { get; set; } = "";

    [Required(ErrorMessage = "Тегіңізді енгізіңіз.")]
    [StringLength(60, MinimumLength = 2, ErrorMessage = "Тегі 2-60 таңба болуы керек.")]
    [Display(Name = "Тегі")]
    public string LastName { get; set; } = "";

    [Required(ErrorMessage = "Email енгізіңіз.")]
    [EmailAddress(ErrorMessage = "Email пішімін тексеріңіз.")]
    [StringLength(254)]
    [Display(Name = "Email")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Құпиясөзді енгізіңіз.")]
    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Құпиясөз кемінде 8 таңба болуы керек.")]
    [Display(Name = "Құпиясөз")]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Құпиясөзді қайталаңыз.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Құпиясөздер сәйкес келмейді.")]
    [Display(Name = "Құпиясөзді қайталау")]
    public string ConfirmPassword { get; set; } = "";
}
