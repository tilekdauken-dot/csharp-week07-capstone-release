using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Campus.Web.Models;

namespace Campus.Tests;

public sealed class IdentityFlowTests
{
    private static HttpClient CreateClient(TestWebApplicationFactory factory) => factory.CreateClient(
        new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });

    private static async Task<string> GetAntiForgeryTokenAsync(HttpClient client, string path)
    {
        var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        var match = Regex.Match(html, "<input[^>]*name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        Assert.True(match.Success, "The rendered form should include an antiforgery token.");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    private static async Task<HttpResponseMessage> RegisterAsync(HttpClient client, string email, string firstName = "Aida")
    {
        var token = await GetAntiForgeryTokenAsync(client, "/Account/Register");
        var values = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["FirstName"] = firstName,
            ["LastName"] = "Student",
            ["Email"] = email,
            ["Password"] = "Student9A",
            ["ConfirmPassword"] = "Student9A"
        };
        return await client.PostAsync("/Account/Register", new FormUrlEncodedContent(values));
    }

    private static async Task<HttpResponseMessage> LoginAsync(HttpClient client, string email, string password)
    {
        var token = await GetAntiForgeryTokenAsync(client, "/Account/Login");
        return await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Email"] = email,
            ["Password"] = password,
            ["RememberMe"] = "false"
        }));
    }

    [Fact]
    public async Task NewRegistrationIsAssignedStudentRoleAndCanLogIn()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = CreateClient(factory);
        var registration = await RegisterAsync(client, "student@example.test");
        Assert.Equal(HttpStatusCode.Redirect, registration.StatusCode);
        Assert.Contains("/Account/Login", registration.Headers.Location!.ToString());
        using var userScope = factory.Services.CreateScope();
        var user = userScope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var saved = await user.FindByEmailAsync("student@example.test");
        Assert.NotNull(saved);
        Assert.True(await user.IsInRoleAsync(saved!, "Student"));
        Assert.False(await user.IsInRoleAsync(saved!, "Admin"));

        var login = await LoginAsync(client, "student@example.test", "Student9A");
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        Assert.Contains("Dashboard", login.Headers.Location!.ToString());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Home/Dashboard")).StatusCode);
    }

    [Fact]
    public async Task InvalidRegistrationReturnsErrorsAndDoesNotCreateAccount()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = CreateClient(factory);
        var token = await GetAntiForgeryTokenAsync(client, "/Account/Register");
        var response = await client.PostAsync("/Account/Register", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["FirstName"] = "A",
            ["LastName"] = "Student",
            ["Email"] = "invalid@example.test",
            ["Password"] = "short",
            ["ConfirmPassword"] = "different"
        }));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
        Assert.Contains("құпиясөз", html, StringComparison.OrdinalIgnoreCase);
        using var scope = factory.Services.CreateScope();
        Assert.Null(await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().FindByEmailAsync("invalid@example.test"));
    }

    [Fact]
    public async Task FailedStudentRoleAssignmentRollsBackTheNewAccount()
    {
        using var factory = new TestWebApplicationFactory(failRoleAssignment: true);
        using var client = CreateClient(factory);

        var response = await RegisterAsync(client, "rollback@example.test");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Тіркелу кезінде қате болды", WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync()));
        using var scope = factory.Services.CreateScope();
        Assert.Null(await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().FindByEmailAsync("rollback@example.test"));
    }

    [Fact]
    public async Task FailedRollbackShowsSupportMessageAndLeavesAnAuditTrail()
    {
        using var factory = new TestWebApplicationFactory(failRoleAssignment: true, failRollback: true);
        using var client = CreateClient(factory);

        var response = await RegisterAsync(client, "rollback-failed@example.test");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Қолдау қызметіне хабарласыңыз", WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync()));
        using var scope = factory.Services.CreateScope();
        Assert.NotNull(await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().FindByEmailAsync("rollback-failed@example.test"));
    }

    [Fact]
    public async Task DuplicateEmailIsRejectedWithoutCreatingASecondAccount()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = CreateClient(factory);
        Assert.Equal(HttpStatusCode.Redirect, (await RegisterAsync(client, "student@example.test")).StatusCode);
        var duplicate = await RegisterAsync(client, "STUDENT@example.test", "Other");
        Assert.Equal(HttpStatusCode.OK, duplicate.StatusCode);
        var html = WebUtility.HtmlDecode(await duplicate.Content.ReadAsStringAsync());
        Assert.Contains("әлдеқашан тіркелген", html, StringComparison.OrdinalIgnoreCase);
        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.Single(await userManager.GetUsersInRoleAsync("Student"));
    }

    [Fact]
    public async Task AnonymousAndStudentUsersCannotAccessAdminListOrDeleteStudents()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = CreateClient(factory);
        var anonymous = await client.GetAsync("/Admin/Students");
        Assert.Equal(HttpStatusCode.Redirect, anonymous.StatusCode);
        Assert.Contains("/Account/Login", anonymous.Headers.Location!.ToString());

        await RegisterAsync(client, "student@example.test");
        await LoginAsync(client, "student@example.test", "Student9A");
        var studentPage = await client.GetAsync("/Student");
        Assert.Equal(HttpStatusCode.OK, studentPage.StatusCode);
        Assert.DoesNotContain("DeleteStudent", await studentPage.Content.ReadAsStringAsync());
        var forbidden = await client.GetAsync("/Admin/Students");
        Assert.Equal(HttpStatusCode.Redirect, forbidden.StatusCode);
        Assert.Contains("AccessDenied", forbidden.Headers.Location!.ToString());

        string studentId;
        using (var scope = factory.Services.CreateScope())
            studentId = (await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>()
                .FindByEmailAsync("student@example.test"))!.Id;
        var token = await GetAntiForgeryTokenAsync(client, "/Home/Dashboard");
        var forgedDelete = await client.PostAsync("/Admin/DeleteStudent", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["id"] = studentId
        }));
        Assert.Equal(HttpStatusCode.Redirect, forgedDelete.StatusCode);
        Assert.Contains("AccessDenied", forgedDelete.Headers.Location!.ToString());
        using (var scope = factory.Services.CreateScope())
            Assert.NotNull(await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().FindByIdAsync(studentId));

        var noToken = await client.PostAsync("/Account/Logout", new FormUrlEncodedContent(new Dictionary<string, string>()));
        Assert.Equal(HttpStatusCode.BadRequest, noToken.StatusCode);
    }

    [Fact]
    public async Task AdminCanListAndDeleteStudentButLogoutRequiresAntiforgeryToken()
    {
        using var factory = new TestWebApplicationFactory();
        using var client = CreateClient(factory);
        await RegisterAsync(client, "student@example.test");
        string studentId;
        using (var scope = factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var student = await users.FindByEmailAsync("student@example.test");
            studentId = student!.Id;
            var admin = new ApplicationUser { UserName = "admin@example.test", Email = "admin@example.test", FirstName = "System", LastName = "Admin" };
            var result = await users.CreateAsync(admin, "AdminPass9");
            Assert.True(result.Succeeded);
            Assert.True((await users.AddToRoleAsync(admin, "Admin")).Succeeded);
        }

        await LoginAsync(client, "admin@example.test", "AdminPass9");
        var list = await client.GetAsync("/Admin/Students");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        Assert.Contains("student@example.test", await list.Content.ReadAsStringAsync());
        var token = await GetAntiForgeryTokenAsync(client, "/Admin/Students");
        var delete = await client.PostAsync("/Admin/DeleteStudent", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["id"] = studentId
        }));
        Assert.Equal(HttpStatusCode.Redirect, delete.StatusCode);
        using (var scope = factory.Services.CreateScope())
            Assert.Null(await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().FindByIdAsync(studentId));

        var dashboard = await client.GetAsync("/Home/Dashboard");
        var html = await dashboard.Content.ReadAsStringAsync();
        var logoutToken = Regex.Match(html, "<input[^>]*name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        Assert.True(logoutToken.Success);
        var logout = await client.PostAsync("/Account/Logout", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = WebUtility.HtmlDecode(logoutToken.Groups[1].Value)
        }));
        Assert.Equal(HttpStatusCode.Redirect, logout.StatusCode);
        Assert.Equal("/", logout.Headers.Location!.ToString());
        Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/Home/Dashboard")).StatusCode);
    }
}
