using SmartCare.API.Contracts;
using SmartCare.API.Models;
using SmartCare.API.Services;

namespace SmartCare.API.Controllers;

[ApiController]
[Authorize]
[Route("api/doctors")]
public class DoctorsController : ControllerBase
{
    private readonly IDoctorService _doctors;
    private readonly IAvailabilityService _availability;

    public DoctorsController(IDoctorService doctors, IAvailabilityService availability)
    {
        _doctors = doctors;
        _availability = availability;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<DoctorCardDto>>> Search([FromQuery] string? name, [FromQuery] int? specialtyId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default) =>
        Ok(await _doctors.SearchAsync(name, specialtyId, page, pageSize, cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<DoctorCardDto>> Get(int id, CancellationToken cancellationToken) =>
        Ok(await _doctors.GetPublicAsync(id, cancellationToken));

    [HttpGet("{id:int}/slots")]
    public async Task<ActionResult<IReadOnlyList<SlotDto>>> Slots(int id, [FromQuery] DateOnly date, CancellationToken cancellationToken) =>
        Ok(await _doctors.GetSlotsAsync(id, date, cancellationToken));

    [HttpGet("{id:int}/availability")]
    public async Task<ActionResult<AvailabilityDto>> Availability(int id, CancellationToken cancellationToken) =>
        Ok(await _availability.GetForDoctorAsync(id, cancellationToken));
}

[ApiController]
[Authorize(Roles = nameof(UserRole.Doctor))]
[Route("api/doctor")]
public class DoctorScheduleController : ControllerBase
{
    private readonly IAvailabilityService _availability;

    public DoctorScheduleController(IAvailabilityService availability)
    {
        _availability = availability;
    }

    [HttpGet("schedule")]
    public async Task<ActionResult<AvailabilityDto>> GetSchedule(CancellationToken cancellationToken) =>
        Ok(await _availability.GetMineAsync(cancellationToken));

    [HttpPut("schedule")]
    public async Task<ActionResult<AvailabilityDto>> ReplaceSchedule(ReplaceAvailabilityRequest request, CancellationToken cancellationToken) =>
        Ok(await _availability.ReplaceMineAsync(request, cancellationToken));

    [HttpGet("absences")]
    public async Task<ActionResult<IReadOnlyList<AbsenceDto>>> Absences(CancellationToken cancellationToken) =>
        Ok(await _availability.GetAbsencesAsync(cancellationToken));

    [HttpPost("absences")]
    public async Task<ActionResult<AbsenceDto>> AddAbsence(CreateAbsenceRequest request, CancellationToken cancellationToken)
    {
        var created = await _availability.AddAbsenceAsync(request, cancellationToken);
        return Created($"/api/doctor/absences/{created.Id}", created);
    }

    [HttpDelete("absences/{id:int}")]
    public async Task<IActionResult> DeleteAbsence(int id, CancellationToken cancellationToken)
    {
        await _availability.DeleteAbsenceAsync(id, cancellationToken);
        return NoContent();
    }
}
