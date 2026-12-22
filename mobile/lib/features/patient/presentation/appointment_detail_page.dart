import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:smartcare/core/network/api_exception.dart';
import 'package:smartcare/core/network/care_api.dart';
import 'package:smartcare/core/theme/app_colors.dart';
import 'package:smartcare/core/utils/clinic_time.dart';
import 'package:smartcare/features/patient/presentation/appointments_page.dart';
import 'package:smartcare/features/patient/presentation/patient_home_page.dart';
import 'package:smartcare/shared/models/models.dart';
import 'package:smartcare/shared/widgets/common.dart';

final appointmentProvider = FutureProvider.autoDispose.family<Appointment, int>((ref, id) => ref.watch(careApiProvider).appointment(id));

class AppointmentDetailPage extends ConsumerWidget {
  const AppointmentDetailPage({super.key, required this.id, this.forDoctor = false});
  final int id;
  final bool forDoctor;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final appointment = ref.watch(appointmentProvider(id));
    return Scaffold(
      appBar: AppBar(title: const Text('Rendez-vous')),
      body: appointment.when(
        loading: () => const Center(child: CircularProgressIndicator(color: AppColors.teal)),
        error: (error, _) => ErrorPane(message: '$error', onRetry: () => ref.invalidate(appointmentProvider(id))),
        data: (item) => ListView(
          padding: const EdgeInsets.all(20),
          children: [
            SmartCard(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  StatusPill(status: item.status),
                  const SizedBox(height: 12),
                  Text(forDoctor ? item.patientName : item.doctorName, style: const TextStyle(fontSize: 24, fontWeight: FontWeight.w700)),
                  Text(item.specialtyName, style: const TextStyle(color: AppColors.teal)),
                  const SizedBox(height: 10),
                  Text(formatClinicMoment(item.startsAtUtc, item.clinicDate), style: const TextStyle(fontSize: 16)),
                  if ((item.reason ?? '').isNotEmpty) ...[
                    const SizedBox(height: 12),
                    Text('Motif', style: TextStyle(color: AppColors.muted)),
                    Text(item.reason!),
                  ],
                  if ((item.decisionNote ?? '').isNotEmpty) ...[
                    const SizedBox(height: 12),
                    const Text('Note', style: TextStyle(color: AppColors.muted)),
                    Text(item.decisionNote!),
                  ],
                ],
              ),
            ),
            const SizedBox(height: 16),
            if (!forDoctor && (item.status == 'Pending' || item.status == 'Accepted'))
              SmartButton(
                label: 'Annuler le rendez-vous',
                secondary: true,
                onPressed: () => _act(context, ref, 'cancel', note: 'Annulé par le patient'),
              ),
            if (forDoctor && item.status == 'Pending') ...[
              SmartButton(label: 'Accepter', onPressed: () => _act(context, ref, 'accept')),
              const SizedBox(height: 10),
              SmartButton(label: 'Refuser', secondary: true, onPressed: () => _askNote(context, ref, 'reject')),
            ],
            if (forDoctor && item.status == 'Accepted') ...[
              SmartButton(label: 'Marquer comme terminé', onPressed: () => _act(context, ref, 'complete')),
              const SizedBox(height: 10),
              SmartButton(label: 'Patient absent', secondary: true, onPressed: () => _act(context, ref, 'no-show')),
              const SizedBox(height: 10),
              SmartButton(label: 'Annuler', secondary: true, onPressed: () => _askNote(context, ref, 'cancel')),
            ],
            if (!forDoctor && item.status == 'Accepted')
              const Padding(
                padding: EdgeInsets.only(top: 12),
                child: Text('Un rendez-vous accepté peut être annulé jusqu’à 2 heures avant l’horaire.', style: TextStyle(color: AppColors.muted)),
              ),
          ],
        ),
      ),
    );
  }

  Future<void> _askNote(BuildContext context, WidgetRef ref, String action) async {
    final note = TextEditingController();
    final ok = await showDialog<bool>(
      context: context,
      builder: (context) => AlertDialog(
        title: Text(action == 'reject' ? 'Refuser la demande' : 'Annuler'),
        content: TextField(controller: note, decoration: const InputDecoration(labelText: 'Note')),
        actions: [
          TextButton(onPressed: () => Navigator.pop(context, false), child: const Text('Retour')),
          FilledButton(onPressed: () => Navigator.pop(context, true), child: const Text('Confirmer')),
        ],
      ),
    );
    final value = note.text;
    note.dispose();
    if (ok == true && context.mounted) {
      await _act(context, ref, action, note: value);
    }
  }

  Future<void> _act(BuildContext context, WidgetRef ref, String action, {String? note}) async {
    try {
      await ref.read(careApiProvider).postAppointment(id, action, note: note);
      ref.invalidate(appointmentProvider(id));
      ref.invalidate(appointmentListProvider);
      ref.invalidate(patientHomeProvider);
      if (context.mounted) ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Rendez-vous mis à jour.')));
    } on ApiException catch (error) {
      if (context.mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(error.message)));
    }
  }
}
