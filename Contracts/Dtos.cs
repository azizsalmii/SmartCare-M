using System.ComponentModel.DataAnnotations;
using SmartCare.API.Models;

namespace SmartCare.API.Contracts;

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

public record AuthResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTime RefreshTokenExpiresAtUtc,
    UserProfileDto User);

public class RegisterRequest
{
    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; set; } = "";

    [Required, MaxLength(128)]
    public string Password { get; set; } = "";

    [Required, MaxLength(80)]
    public string FirstName { get; set; } = "";

    [Required, MaxLength(80)]
    public string LastName { get; set; } = "";

    [MaxLength(30)]
    public string? Phone { get; set; }

    public DateOnly? DateOfBirth { get; set; }
}

public class LoginRequest
{
    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; set; } = "";

    [Required, MaxLength(128)]
    public string Password { get; set; } = "";
}

public class RefreshRequest
{
    [Required]
    public string RefreshToken { get; set; } = "";
}

public class ForgotPasswordRequest
{
    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; set; } = "";
}

public class ResetPasswordRequest
{
    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; set; } = "";

    [Required]
    public string Token { get; set; } = "";

    [Required, MaxLength(128)]
    public string NewPassword { get; set; } = "";
}

public class UpdateProfileRequest
{
    [Required, MaxLength(80)]
    public string FirstName { get; set; } = "";

    [Required, MaxLength(80)]
    public string LastName { get; set; } = "";

    [MaxLength(30)]
    public string? Phone { get; set; }

    public DateOnly? DateOfBirth { get; set; }

    [MaxLength(1000)]
    public string? Bio { get; set; }
}

public class ChangePasswordRequest
{
    [Required]
    public string CurrentPassword { get; set; } = "";

    [Required, MaxLength(128)]
    public string NewPassword { get; set; } = "";
}

public class UserProfileDto
{
    public int Id { get; set; }
    public string Email { get; set; } = "";
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string? Phone { get; set; }
    public UserRole Role { get; set; }
    public bool IsActive { get; set; }
    public int? PatientId { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public int? DoctorId { get; set; }
    public int? SpecialtyId { get; set; }
    public string? SpecialtyName { get; set; }
    public string? LicenseNumber { get; set; }
    public string? Bio { get; set; }
    public int? ConsultationDurationMinutes { get; set; }
}

public class SpecialtyRequest
{
    [Required, MaxLength(120)]
    public string Name { get; set; } = "";

    [MaxLength(500)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;
}

public record SpecialtyDto(int Id, string Name, string? Description, bool IsActive);

public record DoctorCardDto(
    int Id,
    string FirstName,
    string LastName,
    int SpecialtyId,
    string SpecialtyName,
    string? Bio,
    int ConsultationDurationMinutes);

public class AdminCreateDoctorRequest
{
    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; set; } = "";

    [Required, MaxLength(128)]
    public string Password { get; set; } = "";

    [Required, MaxLength(80)]
    public string FirstName { get; set; } = "";

    [Required, MaxLength(80)]
    public string LastName { get; set; } = "";

    [MaxLength(30)]
    public string? Phone { get; set; }

    [Range(1, int.MaxValue)]
    public int SpecialtyId { get; set; }

    [MaxLength(40)]
    public string? LicenseNumber { get; set; }

    [MaxLength(1000)]
    public string? Bio { get; set; }

    [Range(10, 120)]
    public int ConsultationDurationMinutes { get; set; } = 30;
}

public class AdminUpdateDoctorRequest
{
    [Range(1, int.MaxValue)]
    public int SpecialtyId { get; set; }

    [MaxLength(40)]
    public string? LicenseNumber { get; set; }

    [MaxLength(1000)]
    public string? Bio { get; set; }

    [Range(10, 120)]
    public int ConsultationDurationMinutes { get; set; } = 30;
}

public class DoctorAdminDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Email { get; set; } = "";
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string? Phone { get; set; }
    public bool IsActive { get; set; }
    public int SpecialtyId { get; set; }
    public string SpecialtyName { get; set; } = "";
    public string? LicenseNumber { get; set; }
    public string? Bio { get; set; }
    public int ConsultationDurationMinutes { get; set; }
}

public class AvailabilityWindowDto
{
    [Required]
    public DayOfWeek DayOfWeek { get; set; }

    [Required]
    public TimeOnly Start { get; set; }

    [Required]
    public TimeOnly End { get; set; }
}

public class ReplaceAvailabilityRequest
{
    [Range(10, 120)]
    public int ConsultationDurationMinutes { get; set; } = 30;

    [Required]
    public List<AvailabilityWindowDto> Windows { get; set; } = [];
}

public record AvailabilityDto(int DoctorId, int ConsultationDurationMinutes, IReadOnlyList<AvailabilityWindowDto> Windows);

public class CreateAbsenceRequest
{
    [Required]
    public DateOnly StartsOn { get; set; }

    [Required]
    public DateOnly EndsOn { get; set; }

    [MaxLength(300)]
    public string? Reason { get; set; }
}

public record AbsenceDto(int Id, DateOnly StartsOn, DateOnly EndsOn, string? Reason);

public record SlotDto(DateTime StartsAtUtc, DateTime EndsAtUtc, DateOnly ClinicDate, string TimeZone);

public class CreateAppointmentRequest
{
    [Range(1, int.MaxValue)]
    public int DoctorId { get; set; }

    [Required]
    public DateTimeOffset StartsAtUtc { get; set; }

    [MaxLength(500)]
    public string? Reason { get; set; }
}

public class DecisionNoteRequest
{
    [MaxLength(500)]
    public string? Note { get; set; }
}

public class AppointmentDto
{
    public int Id { get; set; }
    public AppointmentStatus Status { get; set; }
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public DateOnly ClinicDate { get; set; }
    public string TimeZone { get; set; } = "";
    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = "";
    public string SpecialtyName { get; set; } = "";
    public int PatientId { get; set; }
    public string PatientName { get; set; } = "";
    public string? Reason { get; set; }
    public string? DecisionNote { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public class SetActiveRequest
{
    public bool IsActive { get; set; }
}

public class AdminUpdateUserRequest
{
    [Required, MaxLength(80)]
    public string FirstName { get; set; } = "";

    [Required, MaxLength(80)]
    public string LastName { get; set; } = "";

    [MaxLength(30)]
    public string? Phone { get; set; }
}

public record NotificationDto(
    int Id,
    NotificationType Type,
    string Title,
    string Body,
    bool IsRead,
    DateTime CreatedAtUtc,
    int? AppointmentId);

public record StatsDto(
    int Patients,
    int Doctors,
    int Specialties,
    int PendingAppointments,
    int AcceptedAppointments,
    int CompletedAppointments,
    int CancelledAppointments,
    int UpcomingAppointments);
