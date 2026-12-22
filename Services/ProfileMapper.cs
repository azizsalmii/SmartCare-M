using SmartCare.API.Models;

namespace SmartCare.API.Services;

public sealed class ProfileMapper
{
    public Contracts.UserProfileDto Map(User user) => new()
    {
        Id = user.Id,
        Email = user.Email,
        FirstName = user.FirstName,
        LastName = user.LastName,
        Phone = user.Phone,
        Role = user.Role,
        IsActive = user.IsActive,
        PatientId = user.Patient?.Id,
        DateOfBirth = user.Patient?.DateOfBirth,
        DoctorId = user.Doctor?.Id,
        SpecialtyId = user.Doctor?.SpecialtyId,
        SpecialtyName = user.Doctor?.Specialty?.Name,
        LicenseNumber = user.Doctor?.LicenseNumber,
        Bio = user.Doctor?.Bio,
        ConsultationDurationMinutes = user.Doctor?.ConsultationDurationMinutes
    };
}
