using SmartCare.API.Contracts;
using SmartCare.API.Models;
using SmartCare.API.Services;

namespace SmartCare.API.Controllers;

[ApiController]
[Authorize]
[Route("api/specialties")]
public class SpecialtiesController : ControllerBase
{
    private readonly ISpecialtyService _specialties;

    public SpecialtiesController(ISpecialtyService specialties)
    {
        _specialties = specialties;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SpecialtyDto>>> List(CancellationToken cancellationToken)
    {
        var activeOnly = User.IsInRole(nameof(UserRole.Patient)) || User.IsInRole(nameof(UserRole.Doctor));
        if (User.IsInRole(nameof(UserRole.Admin)))
        {
            activeOnly = false;
        }

        return Ok(await _specialties.ListAsync(activeOnly, cancellationToken));
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPost]
    public async Task<ActionResult<SpecialtyDto>> Create(SpecialtyRequest request, CancellationToken cancellationToken)
    {
        var created = await _specialties.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(List), new { id = created.Id }, created);
    }

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<SpecialtyDto>> Update(int id, SpecialtyRequest request, CancellationToken cancellationToken) =>
        Ok(await _specialties.UpdateAsync(id, request, cancellationToken));

    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await _specialties.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
