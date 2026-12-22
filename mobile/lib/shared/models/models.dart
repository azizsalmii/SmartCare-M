class UserProfile {
  const UserProfile({
    required this.id,
    required this.email,
    required this.firstName,
    required this.lastName,
    required this.role,
    required this.isActive,
    this.phone,
    this.patientId,
    this.dateOfBirth,
    this.doctorId,
    this.specialtyId,
    this.specialtyName,
    this.licenseNumber,
    this.bio,
    this.consultationDurationMinutes,
  });

  final int id;
  final String email;
  final String firstName;
  final String lastName;
  final String? phone;
  final String role;
  final bool isActive;
  final int? patientId;
  final String? dateOfBirth;
  final int? doctorId;
  final int? specialtyId;
  final String? specialtyName;
  final String? licenseNumber;
  final String? bio;
  final int? consultationDurationMinutes;

  String get fullName => '$firstName $lastName'.trim();
  bool get isPatient => role == 'Patient';
  bool get isDoctor => role == 'Doctor';

  factory UserProfile.fromJson(Map<String, dynamic> json) => UserProfile(
        id: json['id'] as int,
        email: json['email'] as String? ?? '',
        firstName: json['firstName'] as String? ?? '',
        lastName: json['lastName'] as String? ?? '',
        phone: json['phone'] as String?,
        role: json['role'] as String? ?? '',
        isActive: json['isActive'] as bool? ?? false,
        patientId: json['patientId'] as int?,
        dateOfBirth: json['dateOfBirth'] as String?,
        doctorId: json['doctorId'] as int?,
        specialtyId: json['specialtyId'] as int?,
        specialtyName: json['specialtyName'] as String?,
        licenseNumber: json['licenseNumber'] as String?,
        bio: json['bio'] as String?,
        consultationDurationMinutes: json['consultationDurationMinutes'] as int?,
      );
}

class AuthSession {
  const AuthSession({
    required this.accessToken,
    required this.accessTokenExpiresAtUtc,
    required this.refreshToken,
    required this.refreshTokenExpiresAtUtc,
    required this.user,
  });

  final String accessToken;
  final String accessTokenExpiresAtUtc;
  final String refreshToken;
  final String refreshTokenExpiresAtUtc;
  final UserProfile user;

  factory AuthSession.fromJson(Map<String, dynamic> json) => AuthSession(
        accessToken: json['accessToken'] as String,
        accessTokenExpiresAtUtc: json['accessTokenExpiresAtUtc'] as String? ?? '',
        refreshToken: json['refreshToken'] as String,
        refreshTokenExpiresAtUtc: json['refreshTokenExpiresAtUtc'] as String? ?? '',
        user: UserProfile.fromJson(json['user'] as Map<String, dynamic>),
      );
}

class Paged<T> {
  const Paged({required this.items, required this.page, required this.pageSize, required this.totalCount});

  final List<T> items;
  final int page;
  final int pageSize;
  final int totalCount;

  factory Paged.fromJson(Map<String, dynamic> json, T Function(Map<String, dynamic>) parse) => Paged(
        items: (json['items'] as List<dynamic>? ?? const [])
            .map((item) => parse(item as Map<String, dynamic>))
            .toList(),
        page: json['page'] as int? ?? 1,
        pageSize: json['pageSize'] as int? ?? 20,
        totalCount: json['totalCount'] as int? ?? 0,
      );
}

class Specialty {
  const Specialty({required this.id, required this.name, this.description, required this.isActive});
  final int id;
  final String name;
  final String? description;
  final bool isActive;

  factory Specialty.fromJson(Map<String, dynamic> json) => Specialty(
        id: json['id'] as int,
        name: json['name'] as String? ?? '',
        description: json['description'] as String?,
        isActive: json['isActive'] as bool? ?? true,
      );
}

class DoctorCard {
  const DoctorCard({
    required this.id,
    required this.firstName,
    required this.lastName,
    required this.specialtyId,
    required this.specialtyName,
    required this.consultationDurationMinutes,
    this.bio,
  });

  final int id;
  final String firstName;
  final String lastName;
  final int specialtyId;
  final String specialtyName;
  final String? bio;
  final int consultationDurationMinutes;

  String get fullName => '$firstName $lastName';

  factory DoctorCard.fromJson(Map<String, dynamic> json) => DoctorCard(
        id: json['id'] as int,
        firstName: json['firstName'] as String? ?? '',
        lastName: json['lastName'] as String? ?? '',
        specialtyId: json['specialtyId'] as int? ?? 0,
        specialtyName: json['specialtyName'] as String? ?? '',
        bio: json['bio'] as String?,
        consultationDurationMinutes: json['consultationDurationMinutes'] as int? ?? 30,
      );
}

class Slot {
  const Slot({required this.startsAtUtc, required this.endsAtUtc, required this.clinicDate, required this.timeZone});
  final DateTime startsAtUtc;
  final DateTime endsAtUtc;
  final String clinicDate;
  final String timeZone;

  factory Slot.fromJson(Map<String, dynamic> json) => Slot(
        startsAtUtc: DateTime.parse(json['startsAtUtc'] as String),
        endsAtUtc: DateTime.parse(json['endsAtUtc'] as String),
        clinicDate: json['clinicDate'] as String? ?? '',
        timeZone: json['timeZone'] as String? ?? '',
      );
}

class TimeWindow {
  const TimeWindow({required this.dayOfWeek, required this.start, required this.end});
  final String dayOfWeek;
  final String start;
  final String end;

  Map<String, dynamic> toJson() => {'dayOfWeek': dayOfWeek, 'start': start, 'end': end};

  factory TimeWindow.fromJson(Map<String, dynamic> json) => TimeWindow(
        dayOfWeek: json['dayOfWeek'] as String? ?? 'Monday',
        start: json['start'] as String? ?? '08:00:00',
        end: json['end'] as String? ?? '12:00:00',
      );
}

class Availability {
  const Availability({required this.doctorId, required this.consultationDurationMinutes, required this.windows});
  final int doctorId;
  final int consultationDurationMinutes;
  final List<TimeWindow> windows;

  factory Availability.fromJson(Map<String, dynamic> json) => Availability(
        doctorId: json['doctorId'] as int? ?? 0,
        consultationDurationMinutes: json['consultationDurationMinutes'] as int? ?? 30,
        windows: (json['windows'] as List<dynamic>? ?? const [])
            .map((item) => TimeWindow.fromJson(item as Map<String, dynamic>))
            .toList(),
      );
}

class Absence {
  const Absence({required this.id, required this.startsOn, required this.endsOn, this.reason});
  final int id;
  final String startsOn;
  final String endsOn;
  final String? reason;

  factory Absence.fromJson(Map<String, dynamic> json) => Absence(
        id: json['id'] as int,
        startsOn: json['startsOn'] as String? ?? '',
        endsOn: json['endsOn'] as String? ?? '',
        reason: json['reason'] as String?,
      );
}

class Appointment {
  const Appointment({
    required this.id,
    required this.status,
    required this.startsAtUtc,
    required this.endsAtUtc,
    required this.clinicDate,
    required this.timeZone,
    required this.doctorId,
    required this.doctorName,
    required this.specialtyName,
    required this.patientId,
    required this.patientName,
    required this.createdAtUtc,
    this.reason,
    this.decisionNote,
  });

  final int id;
  final String status;
  final DateTime startsAtUtc;
  final DateTime endsAtUtc;
  final String clinicDate;
  final String timeZone;
  final int doctorId;
  final String doctorName;
  final String specialtyName;
  final int patientId;
  final String patientName;
  final String? reason;
  final String? decisionNote;
  final DateTime createdAtUtc;

  factory Appointment.fromJson(Map<String, dynamic> json) => Appointment(
        id: json['id'] as int,
        status: json['status'] as String? ?? '',
        startsAtUtc: DateTime.parse(json['startsAtUtc'] as String),
        endsAtUtc: DateTime.parse(json['endsAtUtc'] as String),
        clinicDate: json['clinicDate'] as String? ?? '',
        timeZone: json['timeZone'] as String? ?? '',
        doctorId: json['doctorId'] as int? ?? 0,
        doctorName: json['doctorName'] as String? ?? '',
        specialtyName: json['specialtyName'] as String? ?? '',
        patientId: json['patientId'] as int? ?? 0,
        patientName: json['patientName'] as String? ?? '',
        reason: json['reason'] as String?,
        decisionNote: json['decisionNote'] as String?,
        createdAtUtc: DateTime.parse(json['createdAtUtc'] as String),
      );
}

class AppNotification {
  const AppNotification({
    required this.id,
    required this.type,
    required this.title,
    required this.body,
    required this.isRead,
    required this.createdAtUtc,
    this.appointmentId,
  });

  final int id;
  final String type;
  final String title;
  final String body;
  final bool isRead;
  final DateTime createdAtUtc;
  final int? appointmentId;

  factory AppNotification.fromJson(Map<String, dynamic> json) => AppNotification(
        id: json['id'] as int,
        type: json['type'] as String? ?? '',
        title: json['title'] as String? ?? '',
        body: json['body'] as String? ?? '',
        isRead: json['isRead'] as bool? ?? false,
        createdAtUtc: DateTime.parse(json['createdAtUtc'] as String),
        appointmentId: json['appointmentId'] as int?,
      );
}

String statusLabel(String status) => switch (status) {
      'Pending' => 'En attente',
      'Accepted' => 'Accepté',
      'Rejected' => 'Refusé',
      'Cancelled' => 'Annulé',
      'Completed' => 'Terminé',
      'NoShow' => 'Absent',
      _ => status,
    };
