using SmartCare.API.Contracts;
using SmartCare.API.Services;

namespace SmartCare.API.Controllers;

[ApiController]
[Authorize]
[Route("api/account")]
public class AccountController : ControllerBase
{
    private readonly IAccountService _account;

    public AccountController(IAccountService account)
    {
        _account = account;
    }

    [HttpGet("me")]
    public async Task<ActionResult<UserProfileDto>> Me(CancellationToken cancellationToken) =>
        Ok(await _account.GetMineAsync(cancellationToken));

    [HttpPut("profile")]
    public async Task<ActionResult<UserProfileDto>> UpdateProfile(UpdateProfileRequest request, CancellationToken cancellationToken) =>
        Ok(await _account.UpdateProfileAsync(request, cancellationToken));

    [HttpPut("password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        await _account.ChangePasswordAsync(request, cancellationToken);
        return NoContent();
    }
}
