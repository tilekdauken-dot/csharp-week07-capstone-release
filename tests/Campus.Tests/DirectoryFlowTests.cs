using System.Net;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using Campus.Web.Data;
using Campus.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace Campus.Tests;

public sealed class DirectoryFlowTests
{
    private static async Task<HttpClient> AdminClientAsync(TestWebApplicationFactory factory)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });
        var password = Guid.NewGuid().ToString("N") + "Az9";
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var admin = new ApplicationUser
        {
            UserName = "directory@example.test", Email = "directory@example.test",
            FirstName = "Test", LastName = "Administrator"
        };
        Assert.True((await users.CreateAsync(admin, password)).Succeeded);
        Assert.True((await users.AddToRoleAsync(admin, "Admin")).Succeeded);
        var login = await client.GetStringAsync("/Account/Login");
        using var response = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = admin.Email, ["Password"] = password,
            ["__RequestVerificationToken"] = Hidden(login, "__RequestVerificationToken")
        }));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return client;
    }

    private static string Hidden(string html, string name)
    {
        var input = Regex.Matches(html, "<input\\b[^>]+>", RegexOptions.IgnoreCase)
            .Select(match => match.Value).First(tag => tag.Contains($"name=\"{name}\"", StringComparison.OrdinalIgnoreCase));
        return WebUtility.HtmlDecode(Regex.Match(input, "value=\"([^\"]*)\"").Groups[1].Value);
    }

    private static MultipartFormDataContent Form(string html, string firstName, string lastName, string specialty)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent(Hidden(html, "__RequestVerificationToken")), "__RequestVerificationToken" },
            { new StringContent(firstName), "FirstName" },
            { new StringContent(lastName), "LastName" },
            { new StringContent(specialty), "Specialty" }
        };
        if (html.Contains("name=\"Revision\"", StringComparison.OrdinalIgnoreCase))
            form.Add(new StringContent(Hidden(html, "Revision")), "Revision");
        return form;
    }

    private static async Task<int> CountAsync(TestWebApplicationFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Students.CountAsync();
    }

    [Fact]
    public async Task DirectoryFiltersAllThreeColumnsAndKeepsStableFiveRecordPages()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = await AdminClientAsync(factory);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            for (int i = 0; i < 13; i++)
                db.Students.Add(new Student
                {
                    FirstName = $"Probe{i:D2}", LastName = $"Family{i:D2}",
                    Specialty = i < 8 ? "Media" : "Physics"
                });
            await db.SaveChangesAsync();
        }
        async Task<string[]> Rows(string query)
        {
            var html = await client.GetStringAsync("/Students?" + query);
            return Regex.Matches(html, @"\bFamily\d{2}\b").Select(m => m.Value).Distinct().ToArray();
        }
        string[] first = ["Family00", "Family01", "Family02", "Family03", "Family04"];
        Assert.Equal(first, await Rows(""));
        Assert.Equal(first, await Rows("searchString=%20%20&pageNumber=-5"));
        Assert.Equal(first, await Rows("searchString=%20Media%20"));
        Assert.Equal(["Family07"], await Rows("searchString=Probe07"));
        // Searching a last name leaves that name in the search box as well.
        var surname = await client.GetStringAsync("/Students?searchString=Family12");
        Assert.Contains("Probe12", surname);
        Assert.DoesNotContain("Probe11", surname);
        Assert.Empty(await Rows("searchString=no-matching-person"));
        Assert.Empty(await Rows("searchString=%25%27%26"));
        Assert.Equal(["Family05", "Family06", "Family07"], await Rows("searchString=Media&pageNumber=2"));
        Assert.Equal(["Family10", "Family11", "Family12"], await Rows("pageNumber=2147483647"));
        string page = WebUtility.HtmlDecode(await client.GetStringAsync("/Students?searchString=Media"));
        Assert.Contains(Regex.Matches(page, "href=\"([^\"]+)\"").Select(m => m.Groups[1].Value),
            link => link.Contains("searchString=Media") && link.Contains("pageNumber=2"));
    }

    [Fact]
    public async Task InvalidUploadAndMissingRequiredNameKeepDatabaseUnchanged()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = await AdminClientAsync(factory);
        int before = await CountAsync(factory);
        string page = await client.GetStringAsync("/Students/Create");
        using var invalidFile = Form(page, "Test", "Student", "Science");
        var file = new ByteArrayContent([1, 2, 3]);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        invalidFile.Add(file, "Avatar", "sample.png");
        using var rejection = await client.PostAsync("/Students/Create", invalidFile);
        Assert.Equal(HttpStatusCode.OK, rejection.StatusCode);
        Assert.Contains("field-validation-error", await rejection.Content.ReadAsStringAsync());
        using var missingName = Form(page, " ", "Student", "Science");
        using var validation = await client.PostAsync("/Students/Create", missingName);
        Assert.Equal(HttpStatusCode.OK, validation.StatusCode);
        Assert.Equal(before, await CountAsync(factory));
    }

    [Fact]
    public async Task AdminCanCreateReadEditAndDeleteDirectoryRecord()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = await AdminClientAsync(factory);
        var page = await client.GetStringAsync("/Students/Create");
        using var create = Form(page, "NewName", "NewFamily", "Physics");
        using var added = await client.PostAsync("/Students/Create", create);
        Assert.Equal(HttpStatusCode.Redirect, added.StatusCode);
        int id;
        using (var scope = factory.Services.CreateScope())
        {
            var record = await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Students.SingleAsync(s => s.FirstName == "NewName");
            Assert.Null(record.ProfileImagePath);
            id = record.Id;
        }
        var details = await client.GetStringAsync($"/Students/Details/{id}");
        Assert.Contains("NewName", details);
        var editPage = await client.GetStringAsync($"/Students/Edit/{id}");
        using var edit = Form(editPage, "EditedName", "NewFamily", "Design");
        using var edited = await client.PostAsync($"/Students/Edit/{id}", edit);
        Assert.Equal(HttpStatusCode.Redirect, edited.StatusCode);
        Assert.Contains("EditedName", await client.GetStringAsync($"/Students/Details/{id}"));
        var confirmation = await client.GetStringAsync($"/Students/Delete/{id}");
        using var remove = Form(confirmation, "EditedName", "NewFamily", "Design");
        using var removed = await client.PostAsync($"/Students/Delete/{id}", remove);
        Assert.Equal(HttpStatusCode.Redirect, removed.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/Students/Details/{id}")).StatusCode);
    }

    [Fact]
    public async Task MigratingExistingStudentPreservesRecordWithNullableAvatar()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
        await using var db = new ApplicationDbContext(options);
        var migrations = db.Database.GetMigrations().ToList();
        int imageMigration = migrations.FindIndex(m => m.Contains("Image", StringComparison.OrdinalIgnoreCase) || m.Contains("Avatar", StringComparison.OrdinalIgnoreCase));
        Assert.True(imageMigration > 0);
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync(migrations[imageMigration - 1]);
        await db.Database.ExecuteSqlRawAsync(
            """INSERT INTO Students (FirstName, LastName, Specialty, Revision) VALUES ('Legacy','Family','Education','00000000-0000-0000-0000-000000000001')""");
        await migrator.MigrateAsync();
        var row = await db.Students.SingleAsync();
        Assert.Equal("Legacy", row.FirstName);
        Assert.Null(row.ProfileImagePath);
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
    }
}
