using SmartCare.API.Contracts;
using SmartCare.API.Models;
using SmartCare.API.Services;

namespace SmartCare.API.Controllers;

[ApiController]
[Authorize]
[Route("api/notifications")]
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _notifications;

    public NotificationsController(INotificationService notifications)
    {
        _notifications = notifications;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<NotificationDto>>> List([FromQuery] bool unreadOnly = false, CancellationToken cancellationToken = default) =>
        Ok(await _notifications.ListAsync(unreadOnly, cancellationToken));

    [HttpPost("{id:int}/read")]
    public async Task<IActionResult> MarkRead(int id, CancellationToken cancellationToken)
    {
        await _notifications.MarkReadAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllRead(CancellationToken cancellationToken)
    {
        await _notifications.MarkAllReadAsync(cancellationToken);
        return NoContent();
    }
}

[ApiController]
[Authorize(Roles = nameof(UserRole.Admin))]
[Route("api/admin")]
public class AdminController : ControllerBase
{
    private readonly IUserAdminService _users;
    private readonly IPatientService _patients;
    private readonly IDoctorService _doctors;
    private readonly IStatsService _stats;

    public AdminController(IUserAdminService users, IPatientService patients, IDoctorService doctors, IStatsService stats)
    {
        _users = users;
        _patients = patients;
        _doctors = doctors;
        _stats = stats;
    }

    [HttpGet("users")]
    public async Task<ActionResult<PagedResult<UserProfileDto>>> Users([FromQuery] UserRole? role, [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default) =>
        Ok(await _users.ListAsync(role, search, page, pageSize, cancellationToken));

    [HttpPatch("users/{id:int}/status")]
    public async Task<IActionResult> SetStatus(int id, SetActiveRequest request, CancellationToken cancellationToken)
    {
        await _users.SetActiveAsync(id, request.IsActive, cancellationToken);
        return NoContent();
    }

    [HttpPut("users/{id:int}")]
    public async Task<ActionResult<UserProfileDto>> UpdateUser(int id, AdminUpdateUserRequest request, CancellationToken cancellationToken) =>
        Ok(await _users.UpdateAsync(id, request, cancellationToken));

    [HttpGet("patients")]
    public async Task<ActionResult<PagedResult<UserProfileDto>>> Patients([FromQuery] string? name, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default) =>
        Ok(await _patients.ListAsync(name, page, pageSize, cancellationToken));

    [HttpGet("doctors")]
    public async Task<ActionResult<PagedResult<DoctorAdminDto>>> Doctors([FromQuery] string? name, [FromQuery] int? specialtyId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default) =>
        Ok(await _doctors.AdminListAsync(name, specialtyId, page, pageSize, cancellationToken));

    [HttpPost("doctors")]
    public async Task<ActionResult<DoctorAdminDto>> CreateDoctor(AdminCreateDoctorRequest request, CancellationToken cancellationToken)
    {
        var created = await _doctors.CreateAsync(request, cancellationToken);
        return Created($"/api/admin/doctors/{created.Id}", created);
    }

    [HttpPut("doctors/{id:int}")]
    public async Task<ActionResult<DoctorAdminDto>> UpdateDoctor(int id, AdminUpdateDoctorRequest request, CancellationToken cancellationToken) =>
        Ok(await _doctors.AdminUpdateAsync(id, request, cancellationToken));

    [HttpGet("stats")]
    public async Task<ActionResult<StatsDto>> Stats(CancellationToken cancellationToken) =>
        Ok(await _stats.GetAsync(cancellationToken));
}
