using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartCare.API.Data;
using SmartCare.API.Models;

namespace SmartCare.API.Tests;

public class AuthTests : IntegrationTest
{
    public AuthTests(SmartCareFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task RegisterLoginRefreshAndRejectsReusedToken()
    {
        var client = Factory.CreateClient();
        var register = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email = "patient@smartcare.test",
            password = "Password1!",
            firstName = "Amir",
            lastName = "Trabelsi",
            phone = "20000000"
        });
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        var created = await register.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Patient", created.GetProperty("user").GetProperty("role").GetString());

        var login = await client.PostAsJsonAsync("/api/auth/login", new { email = "patient@smartcare.test", password = "Password1!" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var tokens = await login.Content.ReadFromJsonAsync<JsonElement>();
        var refresh = tokens.GetProperty("refreshToken").GetString()!;
        var access = tokens.GetProperty("accessToken").GetString()!;

        var me = await Factory.Authed(access).GetAsync("/api/account/me");
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);

        var rotated = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = refresh });
        Assert.Equal(HttpStatusCode.OK, rotated.StatusCode);
        var next = (await rotated.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("refreshToken").GetString();

        var reused = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = refresh });
        Assert.Equal(HttpStatusCode.Unauthorized, reused.StatusCode);
        Assert.Equal("invalid_token", await ErrorCodeAsync(reused));

        var familyRevoked = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = next });
        Assert.Equal(HttpStatusCode.Unauthorized, familyRevoked.StatusCode);
    }

    [Fact]
    public async Task InactiveAccountCannotLoginAndExistingTokenIsRejected()
    {
        var client = Factory.CreateClient();
        await client.PostAsJsonAsync("/api/auth/register", new
        {
            email = "inactive@smartcare.test",
            password = "Password1!",
            firstName = "Sara",
            lastName = "Mansour"
        });
        var login = await client.PostAsJsonAsync("/api/auth/login", new { email = "inactive@smartcare.test", password = "Password1!" });
        var access = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString()!;

        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SmartCareDbContext>();
            var user = await db.Users.SingleAsync(item => item.Email == "inactive@smartcare.test");
            user.IsActive = false;
            await db.SaveChangesAsync();
        }

        var blocked = await client.PostAsJsonAsync("/api/auth/login", new { email = "inactive@smartcare.test", password = "wrong" });
        Assert.Equal(HttpStatusCode.Unauthorized, blocked.StatusCode);

        var disabled = await client.PostAsJsonAsync("/api/auth/login", new { email = "inactive@smartcare.test", password = "Password1!" });
        Assert.Equal(HttpStatusCode.Forbidden, disabled.StatusCode);
        Assert.Equal("account_inactive", await ErrorCodeAsync(disabled));

        var me = await Factory.Authed(access).GetAsync("/api/account/me");
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }

    [Fact]
    public async Task ForgotPasswordReportsThatEmailDeliveryIsNotConfigured()
    {
        var response = await Factory.CreateClient().PostAsJsonAsync("/api/auth/forgot-password", new { email = "anyone@smartcare.test" });
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("email_not_configured", await ErrorCodeAsync(response));
    }

    [Fact]
    public async Task RegisterRejectsWeakPassword()
    {
        var response = await Factory.CreateClient().PostAsJsonAsync("/api/auth/register", new
        {
            email = "weak@smartcare.test",
            password = "password",
            firstName = "Amir",
            lastName = "Trabelsi"
        });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("validation", await ErrorCodeAsync(response));
    }
}
