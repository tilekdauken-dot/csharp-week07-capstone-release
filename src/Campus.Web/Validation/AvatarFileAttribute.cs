using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Campus.Web.Validation;

[AttributeUsage(AttributeTargets.Property)]
public sealed class AvatarFileAttribute : ValidationAttribute, IClientModelValidator
{
    public const int MaxBytes = 2 * 1024 * 1024;
    public const string FormatMessage = "Аватар үшін бір кеңейтімі бар JPEG немесе PNG файлын таңдаңыз.";
    public const string SizeMessage = "Файл бос болмауы және өлшемі 2 МиБ-тан аспауы керек.";

    public static string? Check(IFormFile file)
    {
        if (file.Length is <= 0 or > MaxBytes) return SizeMessage;
        var name = file.FileName;
        if (name.Contains('/') || name.Contains('\\') || name.Count(c => c == '.') != 1 || name.StartsWith('.'))
            return FormatMessage;

        var expectedType = Path.GetExtension(name).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            _ => null
        };
        return expectedType is not null && expectedType.Equals(file.ContentType, StringComparison.OrdinalIgnoreCase)
            ? null : FormatMessage;
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext context)
    {
        if (value is null) return ValidationResult.Success;
        var error = value is IFormFile file ? Check(file) : FormatMessage;
        return error is null ? ValidationResult.Success : new ValidationResult(error);
    }

    public void AddValidation(ClientModelValidationContext context)
    {
        context.Attributes.TryAdd("data-val", "true");
        context.Attributes.TryAdd("data-val-avatarfile", FormatMessage);
        context.Attributes.TryAdd("data-val-avatarsize", SizeMessage);
        context.Attributes.TryAdd("data-val-avatarsize-max", MaxBytes.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }
}
