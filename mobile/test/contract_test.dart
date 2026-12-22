import 'package:flutter_test/flutter_test.dart';
import 'package:smartcare/core/network/api_exception.dart';
import 'package:smartcare/core/utils/clinic_time.dart';
import 'package:smartcare/core/utils/validators.dart';
import 'package:smartcare/shared/models/models.dart';

void main() {
  test('password rules match the API', () {
    expect(validatePassword('password'), isNotNull);
    expect(validatePassword('Password1!'), isNull);
  });

  test('clinic clock stays on UTC+1', () {
    final utc = DateTime.utc(2026, 12, 23, 7, 0);
    expect(formatClock(utc), '08:00');
    expect(formatClinicMoment(utc, '2026-12-23'), '23/12/2026 · 08:00');
  });

  test('appointment json uses the backend contract', () {
    final appointment = Appointment.fromJson({
      'id': 10,
      'status': 'Pending',
      'startsAtUtc': '2026-12-23T07:00:00Z',
      'endsAtUtc': '2026-12-23T07:30:00Z',
      'clinicDate': '2026-12-23',
      'timeZone': 'Africa/Tunis',
      'doctorId': 4,
      'doctorName': 'Ines Ben Ali',
      'specialtyName': 'Cardiologie',
      'patientId': 1,
      'patientName': 'Amir Trabelsi',
      'createdAtUtc': '2026-12-22T09:00:00Z',
    });
    expect(appointment.status, 'Pending');
    expect(statusLabel(appointment.status), 'En attente');
    expect(appointment.doctorId, 4);
  });

  test('api exception reads problem details', () {
    expect(const ApiException(message: 'Ce créneau n\'est pas disponible.', status: 409, code: 'slot_unavailable').code, 'slot_unavailable');
  });
}
