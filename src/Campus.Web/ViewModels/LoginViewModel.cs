using System.ComponentModel.DataAnnotations;

namespace Campus.Web.ViewModels;

public sealed class LoginViewModel
{
    [Required(ErrorMessage = "Email енгізіңіз.")]
    [EmailAddress(ErrorMessage = "Email пішімін тексеріңіз.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Құпиясөзді енгізіңіз.")]
    [DataType(DataType.Password)]
    [Display(Name = "Құпиясөз")]
    public string Password { get; set; } = "";

    [Display(Name = "Мені есте сақтау")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}
