using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SmartCare.API.Models;

namespace SmartCare.API.Tests;

public class AppointmentTests : IntegrationTest
{
    public AppointmentTests(SmartCareFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task PatientBooksAndDoctorAcceptsWhileASecondBookingConflicts()
    {
        var specialtyId = await TestData.SpecialtyAsync(Factory);
        var doctor = await TestData.UserAsync(Factory, UserRole.Doctor, "doctor@smartcare.test", specialtyId);
        var patient = await TestData.UserAsync(Factory, UserRole.Patient, "one@smartcare.test");
        var other = await TestData.UserAsync(Factory, UserRole.Patient, "two@smartcare.test");
        var start = await TestData.TomorrowSlotUtcAsync(Factory);
        var date = DateOnly.FromDateTime(start.AddHours(1));
        await TestData.OpenDayAsync(Factory, doctor.DoctorId!.Value, date);

        var first = await Factory.Authed(patient.Token).PostAsJsonAsync("/api/appointments", new { doctorId = doctor.DoctorId, startsAtUtc = start, reason = "Contrôle" });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        var appointment = await first.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Pending", appointment.GetProperty("status").GetString());
        var id = appointment.GetProperty("id").GetInt32();

        var conflict = await Factory.Authed(other.Token).PostAsJsonAsync("/api/appointments", new { doctorId = doctor.DoctorId, startsAtUtc = start });
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);

        var hidden = await Factory.Authed(other.Token).GetAsync($"/api/appointments/{id}");
        Assert.Equal(HttpStatusCode.NotFound, hidden.StatusCode);

        var forbidden = await Factory.Authed(patient.Token).PostAsync($"/api/appointments/{id}/accept", null);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        var accepted = await Factory.Authed(doctor.Token).PostAsync($"/api/appointments/{id}/accept", null);
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        Assert.Equal("Accepted", (await accepted.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString());

        var doctorNotifications = await Factory.Authed(doctor.Token).GetFromJsonAsync<JsonElement>("/api/notifications");
        Assert.True(doctorNotifications.GetArrayLength() >= 1);
    }

    [Fact]
    public async Task ParallelBookingsAllowOnlyOneWinner()
    {
        var specialtyId = await TestData.SpecialtyAsync(Factory, "Médecine générale");
        var doctor = await TestData.UserAsync(Factory, UserRole.Doctor, "doctor2@smartcare.test", specialtyId);
        var firstPatient = await TestData.UserAsync(Factory, UserRole.Patient, "p1@smartcare.test");
        var secondPatient = await TestData.UserAsync(Factory, UserRole.Patient, "p2@smartcare.test");
        var start = await TestData.TomorrowSlotUtcAsync(Factory);
        await TestData.OpenDayAsync(Factory, doctor.DoctorId!.Value, DateOnly.FromDateTime(start.AddHours(1)));

        var results = await Task.WhenAll(
            Factory.Authed(firstPatient.Token).PostAsJsonAsync("/api/appointments", new { doctorId = doctor.DoctorId, startsAtUtc = start }),
            Factory.Authed(secondPatient.Token).PostAsJsonAsync("/api/appointments", new { doctorId = doctor.DoctorId, startsAtUtc = start }));

        Assert.Equal(1, results.Count(response => response.StatusCode == HttpStatusCode.Created));
        Assert.Equal(1, results.Count(response => response.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task NoShowRequiresTheGracePeriodAndCompletionRequiresTheStart()
    {
        var specialtyId = await TestData.SpecialtyAsync(Factory, "Dermatologie");
        var doctor = await TestData.UserAsync(Factory, UserRole.Doctor, "skin@smartcare.test", specialtyId);
        var patient = await TestData.UserAsync(Factory, UserRole.Patient, "skin-patient@smartcare.test");
        var start = await TestData.TomorrowSlotUtcAsync(Factory);
        await TestData.OpenDayAsync(Factory, doctor.DoctorId!.Value, DateOnly.FromDateTime(start.AddHours(1)));
        var created = await Factory.Authed(patient.Token).PostAsJsonAsync("/api/appointments", new { doctorId = doctor.DoctorId, startsAtUtc = start });
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        Assert.Equal(HttpStatusCode.OK, (await Factory.Authed(doctor.Token).PostAsync($"/api/appointments/{id}/accept", null)).StatusCode);

        Factory.Clock.UtcNow = start.AddMinutes(5);
        var early = await Factory.Authed(doctor.Token).PostAsync($"/api/appointments/{id}/no-show", null);
        Assert.Equal(HttpStatusCode.Conflict, early.StatusCode);
        Assert.Equal("no_show_too_early", await ErrorCodeAsync(early));

        var completed = await Factory.Authed(doctor.Token).PostAsync($"/api/appointments/{id}/complete", null);
        Assert.Equal(HttpStatusCode.OK, completed.StatusCode);
        Assert.Equal("Completed", (await completed.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString());
    }

    [Fact]
    public async Task AcceptedAppointmentCannotBeCancelledInsideTheLeadTime()
    {
        var specialtyId = await TestData.SpecialtyAsync(Factory, "Pédiatrie");
        var doctor = await TestData.UserAsync(Factory, UserRole.Doctor, "pedia@smartcare.test", specialtyId);
        var patient = await TestData.UserAsync(Factory, UserRole.Patient, "pedia-patient@smartcare.test");
        var start = await TestData.TomorrowSlotUtcAsync(Factory);
        await TestData.OpenDayAsync(Factory, doctor.DoctorId!.Value, DateOnly.FromDateTime(start.AddHours(1)));
        var created = await Factory.Authed(patient.Token).PostAsJsonAsync("/api/appointments", new { doctorId = doctor.DoctorId, startsAtUtc = start });
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        await Factory.Authed(doctor.Token).PostAsync($"/api/appointments/{id}/accept", null);

        Factory.Clock.UtcNow = start.AddMinutes(-30);
        var late = await Factory.Authed(patient.Token).PostAsJsonAsync($"/api/appointments/{id}/cancel", new { note = "Empêchement" });
        Assert.Equal(HttpStatusCode.Conflict, late.StatusCode);
        Assert.Equal("cancellation_too_late", await ErrorCodeAsync(late));
    }

    [Fact]
    public async Task AbsenceRemovesTheSlot()
    {
        var specialtyId = await TestData.SpecialtyAsync(Factory, "Neurologie");
        var doctor = await TestData.UserAsync(Factory, UserRole.Doctor, "neuro@smartcare.test", specialtyId);
        var patient = await TestData.UserAsync(Factory, UserRole.Patient, "neuro-patient@smartcare.test");
        var start = await TestData.TomorrowSlotUtcAsync(Factory);
        var date = DateOnly.FromDateTime(start.AddHours(1));
        await TestData.OpenDayAsync(Factory, doctor.DoctorId!.Value, date);

        var absence = await Factory.Authed(doctor.Token).PostAsJsonAsync("/api/doctor/absences", new { startsOn = date, endsOn = date, reason = "Congrès" });
        Assert.Equal(HttpStatusCode.Created, absence.StatusCode);

        var booking = await Factory.Authed(patient.Token).PostAsJsonAsync("/api/appointments", new { doctorId = doctor.DoctorId, startsAtUtc = start });
        Assert.Equal(HttpStatusCode.Conflict, booking.StatusCode);
        Assert.Equal("slot_unavailable", await ErrorCodeAsync(booking));
    }

    [Fact]
    public async Task PatientCannotReadAdminStats()
    {
        var patient = await TestData.UserAsync(Factory, UserRole.Patient, "plain@smartcare.test");
        var response = await Factory.Authed(patient.Token).GetAsync("/api/admin/stats");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
