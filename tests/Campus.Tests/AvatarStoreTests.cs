using System.ComponentModel.DataAnnotations;
using Campus.Web.Services;
using Campus.Web.Validation;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace Campus.Tests;

public sealed class AvatarStoreTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("campus-avatar-tests-");
    private readonly AvatarStore _store;

    public AvatarStoreTests() => _store = new AvatarStore(new TestEnvironment { ContentRootPath = _root.FullName });
    public void Dispose() => _root.Delete(recursive: true);

    internal static byte[] ImageBytes(bool png = true, int width = 2, int height = 2)
    {
        using var image = new Image<Rgba32>(width, height, new Rgba32(25, 55, 120));
        using var bytes = new MemoryStream();
        if (png) image.SaveAsPng(bytes);
        else image.SaveAsJpeg(bytes);
        return bytes.ToArray();
    }

    private static FormFile Upload(string name, string mime, byte[] bytes) =>
        new(new MemoryStream(bytes), 0, bytes.Length, "Avatar", name)
        { Headers = new HeaderDictionary(), ContentType = mime };

    [Theory]
    [InlineData("myphoto.PNG", "image/png", true, ".png")]
    [InlineData("portrait.jpeg", "image/jpeg", false, ".jpg")]
    [InlineData("фото.jpg", "image/jpeg", false, ".jpg")]
    public async Task AcceptedPhotoGetsUniqueRelativeNameAndRemainsDecodable(string name, string mime, bool png, string extension)
    {
        var input = ImageBytes(png);
        string path = await _store.SaveAsync(Upload(name, mime, input));
        Assert.StartsWith("uploads/", path);
        Assert.Equal(extension, Path.GetExtension(path));
        Assert.True(Guid.TryParseExact(Path.GetFileNameWithoutExtension(path), "N", out _));
        Assert.NotEqual(path, await _store.SaveAsync(Upload(name, mime, input)));
        var result = _store.Open(path)!.Value;
        using (result.Content)
        using (var image = await Image.LoadAsync(result.Content))
        {
            Assert.Equal(mime, result.ContentType);
            Assert.Equal(2, image.Width);
        }
        _store.Delete(path);
        Assert.Null(_store.Open(path));
    }

    [Theory]
    [InlineData("test.exe", "image/png", "png")]
    [InlineData("test.exe.png", "image/png", "png")]
    [InlineData("../test.png", "image/png", "png")]
    [InlineData("test.png", "text/plain", "png")]
    [InlineData("test.jpg", "image/jpeg", "png")]
    [InlineData("test.png", "image/png", "empty")]
    [InlineData("test.png", "image/png", "corrupt")]
    [InlineData("test.png", "image/png", "oversize")]
    [InlineData("test.png", "image/png", "pixels")]
    public async Task InvalidFilesAreRejectedBeforeStorage(string name, string mime, string sample)
    {
        byte[] input = sample switch
        {
            "empty" => [],
            "corrupt" => [137,80,78,71,13,10,26,10,0,0,0,0,73,69,78,68,174,66,96,130],
            "oversize" => new byte[AvatarFileAttribute.MaxBytes + 1],
            "pixels" => ImageBytes(width: 2001, height: 2000),
            _ => ImageBytes()
        };
        await Assert.ThrowsAsync<ValidationException>(() => _store.SaveAsync(Upload(name, mime, input)));
        Assert.Empty(_root.EnumerateFiles("*", SearchOption.AllDirectories));
    }

    [Fact]
    public void OnlyServerAssignedPathsAreReadOrDeleted()
    {
        var other = Path.Combine(_root.FullName, "keep.txt");
        File.WriteAllText(other, "unchanged");
        string[] invalid = [other, "uploads/../../keep.txt", "keep.txt", "uploads/user.png"];
        foreach (var path in invalid)
        {
            Assert.Null(_store.Open(path));
            _store.Delete(path);
        }
        Assert.Equal("unchanged", File.ReadAllText(other));
    }

    private sealed class TestEnvironment : IWebHostEnvironment
    {
        public required string ContentRootPath { get; set; }
        public string EnvironmentName { get; set; } = "Testing";
        public string ApplicationName { get; set; } = "Campus.Tests";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = "";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    }
}
