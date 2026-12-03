using System.ComponentModel.DataAnnotations;
using Campus.Web.Validation;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;

namespace Campus.Web.Services;

public sealed class AvatarStore(IWebHostEnvironment environment)
{
    private const int MaxPixels = 4_000_000;
    private const string InvalidImage = "Суретті оқу мүмкін болмады. Жарамды JPEG немесе PNG файлын таңдаңыз.";
    private readonly string _directory = Path.Combine(environment.ContentRootPath, "App_Data", "uploads");

    public async Task<string> SaveAsync(IFormFile file)
    {
        if (AvatarFileAttribute.Check(file) is { } error) throw new ValidationException(error);
        using var source = file.OpenReadStream();
        using var buffer = new MemoryStream((int)file.Length);
        var block = new byte[81920];
        int read;
        while ((read = await source.ReadAsync(block)) > 0)
        {
            if (buffer.Length + read > AvatarFileAttribute.MaxBytes)
                throw new ValidationException(AvatarFileAttribute.SizeMessage);
            await buffer.WriteAsync(block.AsMemory(0, read));
        }

        bool png = file.ContentType.Equals("image/png", StringComparison.OrdinalIgnoreCase);
        if (!HasSignatureAndEnd(buffer.GetBuffer().AsSpan(0, (int)buffer.Length), png))
            throw new ValidationException(InvalidImage);

        var options = new DecoderOptions { SkipMetadata = true, MaxFrames = 1 };
        Image image;
        try
        {
            buffer.Position = 0;
            var info = await Image.IdentifyAsync(options, buffer);
            if ((long)info.Width * info.Height > MaxPixels)
                throw new ValidationException("Сурет 4 миллион пиксельден аспауы керек.");
            buffer.Position = 0;
            image = await Image.LoadAsync(options, buffer);
        }
        catch (Exception ex) when (ex is UnknownImageFormatException or InvalidImageContentException or NotSupportedException or EndOfStreamException)
        {
            throw new ValidationException(InvalidImage, ex);
        }

        using (image)
        {
            Directory.CreateDirectory(_directory);
            var name = Guid.NewGuid().ToString("N") + (png ? ".png" : ".jpg");
            var path = Path.Combine(_directory, name);
            await using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            try
            {
                IImageEncoder encoder = png ? new PngEncoder { SkipMetadata = true } : new JpegEncoder { SkipMetadata = true };
                await image.SaveAsync(output, encoder);
                await output.FlushAsync();
            }
            catch
            {
                await output.DisposeAsync();
                File.Delete(path);
                throw;
            }
            return "uploads/" + name;
        }
    }

    private static bool HasSignatureAndEnd(ReadOnlySpan<byte> bytes, bool png)
    {
        if (png)
        {
            ReadOnlySpan<byte> signature = [137, 80, 78, 71, 13, 10, 26, 10];
            ReadOnlySpan<byte> end = [0, 0, 0, 0, 73, 69, 78, 68, 174, 66, 96, 130];
            return bytes.StartsWith(signature) && bytes.EndsWith(end);
        }
        ReadOnlySpan<byte> start = [255, 216, 255];
        ReadOnlySpan<byte> tail = [255, 217];
        return bytes.StartsWith(start) && bytes.EndsWith(tail);
    }

    private static string? StoredName(string? path)
    {
        if (path is null || !path.StartsWith("uploads/", StringComparison.Ordinal)) return null;
        var name = path["uploads/".Length..];
        return name.Length == 36 && (name.EndsWith(".png", StringComparison.Ordinal) || name.EndsWith(".jpg", StringComparison.Ordinal))
            && Guid.TryParseExact(name[..32], "N", out _) ? name : null;
    }

    public (Stream Content, string ContentType)? Open(string? path)
    {
        if (StoredName(path) is not { } name) return null;
        try
        {
            var stream = new FileStream(Path.Combine(_directory, name), FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            return (stream, name.EndsWith(".png", StringComparison.Ordinal) ? "image/png" : "image/jpeg");
        }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }

    public void Delete(string? path)
    {
        if (StoredName(path) is not { } name) return;
        try { File.Delete(Path.Combine(_directory, name)); }
        catch (DirectoryNotFoundException) { }
    }
}
