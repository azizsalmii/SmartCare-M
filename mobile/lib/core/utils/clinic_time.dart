DateTime toClinic(DateTime value) => value.toUtc().add(const Duration(hours: 1));

String formatClinicDate(String clinicDate) {
  final parts = clinicDate.split('-');
  if (parts.length != 3) return clinicDate;
  return '${parts[2]}/${parts[1]}/${parts[0]}';
}

String formatClinicMoment(DateTime utc, String clinicDate) {
  final local = toClinic(utc);
  final hh = local.hour.toString().padLeft(2, '0');
  final mm = local.minute.toString().padLeft(2, '0');
  return '${formatClinicDate(clinicDate)} · $hh:$mm';
}

String formatClock(DateTime utc) {
  final local = toClinic(utc);
  return '${local.hour.toString().padLeft(2, '0')}:${local.minute.toString().padLeft(2, '0')}';
}

const weekdayLabels = <String, String>{
  'Monday': 'Lundi',
  'Tuesday': 'Mardi',
  'Wednesday': 'Mercredi',
  'Thursday': 'Jeudi',
  'Friday': 'Vendredi',
  'Saturday': 'Samedi',
  'Sunday': 'Dimanche',
};

const weekdayOrder = [
  'Monday',
  'Tuesday',
  'Wednesday',
  'Thursday',
  'Friday',
  'Saturday',
  'Sunday',
];
