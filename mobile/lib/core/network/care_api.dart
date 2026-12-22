import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:smartcare/core/network/dio_client.dart';
import 'package:smartcare/core/storage/token_store.dart';
import 'package:smartcare/shared/models/models.dart';

final careApiProvider = Provider<CareApi>((ref) => CareApi(ref.watch(dioProvider), ref.watch(tokenStoreProvider)));

class CareApi {
  CareApi(this._dio, this._store);

  final Dio _dio;
  final TokenStore _store;

  Future<AuthSession> register(Map<String, dynamic> body) => guard(() async {
        final response = await _dio.post<Map<String, dynamic>>('/api/auth/register', data: body);
        final session = AuthSession.fromJson(response.data!);
        await _store.save(session.accessToken, session.refreshToken);
        return session;
      });

  Future<AuthSession> login(String email, String password) => guard(() async {
        final response = await _dio.post<Map<String, dynamic>>('/api/auth/login', data: {'email': email, 'password': password});
        final session = AuthSession.fromJson(response.data!);
        await _store.save(session.accessToken, session.refreshToken);
        return session;
      });

  Future<void> logout() async {
    final refresh = await _store.readRefresh();
    try {
      if (refresh != null) {
        await _dio.post<void>('/api/auth/logout', data: {'refreshToken': refresh});
      }
    } catch (_) {
      // La session locale est effacée même si le serveur est injoignable.
    }
    await _store.clear();
  }

  Future<UserProfile> me() => guard(() async {
        final response = await _dio.get<Map<String, dynamic>>('/api/account/me');
        return UserProfile.fromJson(response.data!);
      });

  Future<UserProfile> updateProfile(Map<String, dynamic> body) => guard(() async {
        final response = await _dio.put<Map<String, dynamic>>('/api/account/profile', data: body);
        return UserProfile.fromJson(response.data!);
      });

  Future<void> changePassword(String currentPassword, String newPassword) => guard(() async {
        await _dio.put<void>('/api/account/password', data: {
          'currentPassword': currentPassword,
          'newPassword': newPassword,
        });
      });

  Future<List<Specialty>> specialties() => guard(() async {
        final response = await _dio.get<List<dynamic>>('/api/specialties');
        return response.data!.map((item) => Specialty.fromJson(item as Map<String, dynamic>)).toList();
      });

  Future<Paged<DoctorCard>> doctors({String? name, int? specialtyId, int page = 1}) => guard(() async {
        final response = await _dio.get<Map<String, dynamic>>('/api/doctors', queryParameters: {
          'page': page,
          'pageSize': 20,
          if (name != null && name.trim().isNotEmpty) 'name': name.trim(),
          if (specialtyId != null) 'specialtyId': specialtyId,
        });
        return Paged.fromJson(response.data!, DoctorCard.fromJson);
      });

  Future<DoctorCard> doctor(int id) => guard(() async {
        final response = await _dio.get<Map<String, dynamic>>('/api/doctors/$id');
        return DoctorCard.fromJson(response.data!);
      });

  Future<List<Slot>> slots(int doctorId, String date) => guard(() async {
        final response = await _dio.get<List<dynamic>>('/api/doctors/$doctorId/slots', queryParameters: {'date': date});
        return response.data!.map((item) => Slot.fromJson(item as Map<String, dynamic>)).toList();
      });

  Future<Availability> doctorAvailability(int doctorId) => guard(() async {
        final response = await _dio.get<Map<String, dynamic>>('/api/doctors/$doctorId/availability');
        return Availability.fromJson(response.data!);
      });

  Future<Appointment> book({required int doctorId, required DateTime startsAtUtc, String? reason}) => guard(() async {
        final response = await _dio.post<Map<String, dynamic>>('/api/appointments', data: {
          'doctorId': doctorId,
          'startsAtUtc': startsAtUtc.toUtc().toIso8601String(),
          if (reason != null && reason.trim().isNotEmpty) 'reason': reason.trim(),
        });
        return Appointment.fromJson(response.data!);
      });

  Future<Paged<Appointment>> appointments({String? status, bool upcoming = false, int page = 1, int pageSize = 20}) =>
      guard(() async {
        final response = await _dio.get<Map<String, dynamic>>('/api/appointments', queryParameters: {
          'page': page,
          'pageSize': pageSize,
          'upcoming': upcoming,
          if (status != null) 'status': status,
        });
        return Paged.fromJson(response.data!, Appointment.fromJson);
      });

  Future<Appointment> appointment(int id) => guard(() async {
        final response = await _dio.get<Map<String, dynamic>>('/api/appointments/$id');
        return Appointment.fromJson(response.data!);
      });

  Future<Appointment> postAppointment(int id, String action, {String? note}) => guard(() async {
        final response = await _dio.post<Map<String, dynamic>>(
          '/api/appointments/$id/$action',
          data: note == null ? <String, dynamic>{} : {'note': note},
        );
        return Appointment.fromJson(response.data!);
      });

  Future<List<AppNotification>> notifications({bool unreadOnly = false}) => guard(() async {
        final response = await _dio.get<List<dynamic>>('/api/notifications', queryParameters: {'unreadOnly': unreadOnly});
        return response.data!.map((item) => AppNotification.fromJson(item as Map<String, dynamic>)).toList();
      });

  Future<void> markRead(int id) => guard(() => _dio.post<void>('/api/notifications/$id/read'));

  Future<Availability> mySchedule() => guard(() async {
        final response = await _dio.get<Map<String, dynamic>>('/api/doctor/schedule');
        return Availability.fromJson(response.data!);
      });

  Future<Availability> replaceSchedule(int duration, List<TimeWindow> windows) => guard(() async {
        final response = await _dio.put<Map<String, dynamic>>('/api/doctor/schedule', data: {
          'consultationDurationMinutes': duration,
          'windows': windows.map((window) => window.toJson()).toList(),
        });
        return Availability.fromJson(response.data!);
      });

  Future<List<Absence>> absences() => guard(() async {
        final response = await _dio.get<List<dynamic>>('/api/doctor/absences');
        return response.data!.map((item) => Absence.fromJson(item as Map<String, dynamic>)).toList();
      });

  Future<Absence> addAbsence({required String startsOn, required String endsOn, String? reason}) => guard(() async {
        final response = await _dio.post<Map<String, dynamic>>('/api/doctor/absences', data: {
          'startsOn': startsOn,
          'endsOn': endsOn,
          if (reason != null && reason.trim().isNotEmpty) 'reason': reason.trim(),
        });
        return Absence.fromJson(response.data!);
      });

  Future<void> deleteAbsence(int id) => guard(() => _dio.delete<void>('/api/doctor/absences/$id'));
}
