using SmartCare.API.Contracts;
using SmartCare.API.Models;
using SmartCare.API.Services;

namespace SmartCare.API.Controllers;

[ApiController]
[Authorize]
[Route("api/appointments")]
public class AppointmentsController : ControllerBase
{
    private readonly IAppointmentService _appointments;

    public AppointmentsController(IAppointmentService appointments)
    {
        _appointments = appointments;
    }

    [Authorize(Roles = nameof(UserRole.Patient))]
    [HttpPost]
    public async Task<ActionResult<AppointmentDto>> Create(CreateAppointmentRequest request, CancellationToken cancellationToken)
    {
        var created = await _appointments.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<AppointmentDto>>> List([FromQuery] AppointmentStatus? status, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, [FromQuery] bool upcoming = false, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default) =>
        Ok(await _appointments.ListAsync(status, from, to, upcoming, page, pageSize, cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AppointmentDto>> Get(int id, CancellationToken cancellationToken) =>
        Ok(await _appointments.GetAsync(id, cancellationToken));

    [Authorize(Roles = nameof(UserRole.Doctor))]
    [HttpPost("{id:int}/accept")]
    public async Task<ActionResult<AppointmentDto>> Accept(int id, CancellationToken cancellationToken) =>
        Ok(await _appointments.AcceptAsync(id, cancellationToken));

    [Authorize(Roles = nameof(UserRole.Doctor))]
    [HttpPost("{id:int}/reject")]
    public async Task<ActionResult<AppointmentDto>> Reject(int id, DecisionNoteRequest request, CancellationToken cancellationToken) =>
        Ok(await _appointments.RejectAsync(id, request, cancellationToken));

    [HttpPost("{id:int}/cancel")]
    public async Task<ActionResult<AppointmentDto>> Cancel(int id, DecisionNoteRequest request, CancellationToken cancellationToken) =>
        Ok(await _appointments.CancelAsync(id, request, cancellationToken));

    [Authorize(Roles = nameof(UserRole.Doctor))]
    [HttpPost("{id:int}/complete")]
    public async Task<ActionResult<AppointmentDto>> Complete(int id, CancellationToken cancellationToken) =>
        Ok(await _appointments.CompleteAsync(id, cancellationToken));

    [Authorize(Roles = nameof(UserRole.Doctor))]
    [HttpPost("{id:int}/no-show")]
    public async Task<ActionResult<AppointmentDto>> NoShow(int id, CancellationToken cancellationToken) =>
        Ok(await _appointments.MarkNoShowAsync(id, cancellationToken));
}
