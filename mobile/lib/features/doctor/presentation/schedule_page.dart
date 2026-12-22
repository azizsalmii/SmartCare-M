import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:smartcare/core/network/api_exception.dart';
import 'package:smartcare/core/network/care_api.dart';
import 'package:smartcare/core/theme/app_colors.dart';
import 'package:smartcare/core/utils/clinic_time.dart';
import 'package:smartcare/features/doctor/presentation/doctor_home_page.dart';
import 'package:smartcare/shared/models/models.dart';
import 'package:smartcare/shared/widgets/common.dart';

final scheduleBundleProvider = FutureProvider.autoDispose((ref) async {
  final api = ref.watch(careApiProvider);
  return (availability: await api.mySchedule(), absences: await api.absences());
});

class SchedulePage extends ConsumerStatefulWidget {
  const SchedulePage({super.key});

  @override
  ConsumerState<SchedulePage> createState() => _SchedulePageState();
}

class _SchedulePageState extends ConsumerState<SchedulePage> {
  int _duration = 30;
  final Map<String, bool> _enabled = {for (final day in weekdayOrder) day: false};
  final Map<String, String> _start = {for (final day in weekdayOrder) day: '08:00:00'};
  final Map<String, String> _end = {for (final day in weekdayOrder) day: '12:00:00'};
  var _loaded = false;
  var _busy = false;

  void _hydrate(Availability availability) {
    if (_loaded) return;
    _duration = availability.consultationDurationMinutes;
    for (final day in weekdayOrder) {
      _enabled[day] = false;
    }
    for (final window in availability.windows) {
      _enabled[window.dayOfWeek] = true;
      _start[window.dayOfWeek] = window.start;
      _end[window.dayOfWeek] = window.end;
    }
    _loaded = true;
  }

  @override
  Widget build(BuildContext context) {
    final bundle = ref.watch(scheduleBundleProvider);
    return SafeArea(
      child: bundle.when(
        loading: () => const Center(child: CircularProgressIndicator(color: AppColors.teal)),
        error: (error, _) => ErrorPane(message: '$error', onRetry: () => ref.invalidate(scheduleBundleProvider)),
        data: (data) {
          _hydrate(data.availability);
          return ListView(
            padding: const EdgeInsets.fromLTRB(20, 16, 20, 24),
            children: [
              const Text('Planning', style: TextStyle(fontSize: 28, fontWeight: FontWeight.w700)),
              const Text('Les jours désactivés sont non travaillés. Les heures sont celles de la clinique.', style: TextStyle(color: AppColors.muted)),
              const SizedBox(height: 12),
              DropdownButtonFormField<int>(
                initialValue: _duration,
                decoration: const InputDecoration(labelText: 'Durée de consultation'),
                items: const [20, 30, 45, 60].map((value) => DropdownMenuItem(value: value, child: Text('$value min'))).toList(),
                onChanged: (value) => setState(() => _duration = value ?? 30),
              ),
              const SizedBox(height: 12),
              ...weekdayOrder.map((day) => SwitchListTile(
                    contentPadding: EdgeInsets.zero,
                    title: Text(weekdayLabels[day]!),
                    subtitle: Text('${_label(_start[day]!)} – ${_label(_end[day]!)}'),
                    value: _enabled[day] ?? false,
                    onChanged: (value) => setState(() => _enabled[day] = value),
                  )),
              const SizedBox(height: 8),
              SmartButton(label: 'Enregistrer la semaine', busy: _busy, onPressed: _save),
              const SizedBox(height: 24),
              const Text('Absences', style: TextStyle(fontSize: 18, fontWeight: FontWeight.w700)),
              const SizedBox(height: 8),
              ...data.absences.map((absence) => ListTile(
                    contentPadding: EdgeInsets.zero,
                    title: Text('${formatClinicDate(absence.startsOn)} → ${formatClinicDate(absence.endsOn)}'),
                    subtitle: Text(absence.reason ?? 'Sans motif'),
                    trailing: IconButton(onPressed: () => _delete(absence.id), icon: const Icon(Icons.delete_outline)),
                  )),
              TextButton(onPressed: _addAbsence, child: const Text('Déclarer une absence')),
            ],
          );
        },
      ),
    );
  }

  String _label(String time) => time.length >= 5 ? time.substring(0, 5) : time;

  Future<void> _save() async {
    setState(() => _busy = true);
    try {
      final windows = [
        for (final day in weekdayOrder)
          if (_enabled[day] == true) TimeWindow(dayOfWeek: day, start: _start[day]!, end: _end[day]!),
      ];
      await ref.read(careApiProvider).replaceSchedule(_duration, windows);
      _loaded = false;
      ref.invalidate(scheduleBundleProvider);
      ref.invalidate(doctorHomeProvider);
      if (mounted) ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Planning enregistré.')));
    } on ApiException catch (error) {
      if (mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(error.message)));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _addAbsence() async {
    final now = DateTime.now();
    final range = await showDateRangePicker(context: context, firstDate: now, lastDate: now.add(const Duration(days: 366)));
    if (range == null) return;
    try {
      String iso(DateTime value) => '${value.year.toString().padLeft(4, '0')}-${value.month.toString().padLeft(2, '0')}-${value.day.toString().padLeft(2, '0')}';
      await ref.read(careApiProvider).addAbsence(startsOn: iso(range.start), endsOn: iso(range.end));
      _loaded = false;
      ref.invalidate(scheduleBundleProvider);
    } on ApiException catch (error) {
      if (mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(error.message)));
    }
  }

  Future<void> _delete(int id) async {
    try {
      await ref.read(careApiProvider).deleteAbsence(id);
      ref.invalidate(scheduleBundleProvider);
    } on ApiException catch (error) {
      if (mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(error.message)));
    }
  }
}
