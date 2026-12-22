import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:smartcare/core/network/api_exception.dart';
import 'package:smartcare/core/network/care_api.dart';
import 'package:smartcare/core/theme/app_colors.dart';
import 'package:smartcare/core/utils/clinic_time.dart';
import 'package:smartcare/features/patient/presentation/patient_home_page.dart';
import 'package:smartcare/shared/models/models.dart';
import 'package:smartcare/shared/widgets/care_chrome.dart';
import 'package:smartcare/shared/widgets/common.dart';

final doctorDetailProvider = FutureProvider.autoDispose.family<DoctorCard, int>((ref, id) => ref.watch(careApiProvider).doctor(id));

final slotDateProvider = StateProvider.autoDispose.family<DateTime, int>((ref, id) => DateTime.now().add(const Duration(days: 1)));

final slotsProvider = FutureProvider.autoDispose.family<List<Slot>, int>((ref, id) {
  final date = ref.watch(slotDateProvider(id));
  final iso = '${date.year.toString().padLeft(4, '0')}-${date.month.toString().padLeft(2, '0')}-${date.day.toString().padLeft(2, '0')}';
  return ref.watch(careApiProvider).slots(id, iso);
});

class DoctorDetailPage extends ConsumerWidget {
  const DoctorDetailPage({super.key, required this.id});
  final int id;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final doctor = ref.watch(doctorDetailProvider(id));
    final slots = ref.watch(slotsProvider(id));
    final date = ref.watch(slotDateProvider(id));
    return Scaffold(
      appBar: AppBar(title: const Text('Médecin')),
      body: doctor.when(
        loading: () => const Center(child: CircularProgressIndicator(color: AppColors.teal)),
        error: (error, _) => ErrorPane(message: '$error', onRetry: () => ref.invalidate(doctorDetailProvider(id))),
        data: (item) => ListView(
          padding: const EdgeInsets.fromLTRB(20, 8, 20, 24),
          children: [
            SmartCard(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Row(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      DoctorPortrait(name: item.fullName, id: item.id, width: 96, height: 124, radius: 22),
                      const SizedBox(width: 14),
                      Expanded(
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Text(item.fullName, style: const TextStyle(fontSize: 22, fontWeight: FontWeight.w700, letterSpacing: -0.3)),
                            const SizedBox(height: 4),
                            Text(item.specialtyName, style: const TextStyle(color: AppColors.tealDeep, fontWeight: FontWeight.w700)),
                            const SizedBox(height: 8),
                            Text('${item.consultationDurationMinutes} min', style: const TextStyle(color: AppColors.muted, fontSize: 13)),
                          ],
                        ),
                      ),
                    ],
                  ),
                  if (item.bio != null && item.bio!.trim().isNotEmpty) ...[
                    const SizedBox(height: 14),
                    Text(item.bio!.trim(), style: const TextStyle(color: AppColors.ink, height: 1.45)),
                  ],
                ],
              ),
            ),
            const SizedBox(height: 18),
            Row(
              children: [
                const Expanded(child: Text('Créneaux', style: TextStyle(fontSize: 18, fontWeight: FontWeight.w700))),
                TextButton(
                  onPressed: () async {
                    final picked = await showDatePicker(
                      context: context,
                      firstDate: DateTime.now(),
                      lastDate: DateTime.now().add(const Duration(days: 90)),
                      initialDate: date,
                    );
                    if (picked != null) ref.read(slotDateProvider(id).notifier).state = picked;
                  },
                  child: Text('${date.day.toString().padLeft(2, '0')}/${date.month.toString().padLeft(2, '0')}'),
                ),
              ],
            ),
            slots.when(
              loading: () => const Padding(padding: EdgeInsets.all(24), child: Center(child: CircularProgressIndicator(color: AppColors.teal))),
              error: (error, _) => Text('$error', style: const TextStyle(color: AppColors.rejected)),
              data: (items) => items.isEmpty
                  ? const Padding(padding: EdgeInsets.symmetric(vertical: 12), child: Text('Aucun créneau libre ce jour-là.', style: TextStyle(color: AppColors.muted)))
                  : Wrap(
                      spacing: 8,
                      runSpacing: 8,
                      children: items.map((slot) => ActionChip(
                        label: Text(formatClock(slot.startsAtUtc)),
                        onPressed: () => _book(context, ref, item, slot),
                      )).toList(),
                    ),
            ),
          ],
        ),
      ),
    );
  }

  Future<void> _book(BuildContext context, WidgetRef ref, DoctorCard doctor, Slot slot) async {
    final reason = TextEditingController();
    final confirmed = await showModalBottomSheet<bool>(
      context: context,
      isScrollControlled: true,
      showDragHandle: true,
      builder: (context) => Padding(
        padding: EdgeInsets.fromLTRB(20, 8, 20, 20 + MediaQuery.viewInsetsOf(context).bottom),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(doctor.fullName, style: const TextStyle(fontSize: 20, fontWeight: FontWeight.w700)),
            const SizedBox(height: 4),
            Text(formatClinicMoment(slot.startsAtUtc, slot.clinicDate)),
            const SizedBox(height: 12),
            TextField(controller: reason, decoration: const InputDecoration(labelText: 'Motif (facultatif)')),
            const SizedBox(height: 16),
            SmartButton(label: 'Confirmer la demande', onPressed: () => Navigator.pop(context, true)),
          ],
        ),
      ),
    );
    if (confirmed != true || !context.mounted) {
      reason.dispose();
      return;
    }
    try {
      final created = await ref.read(careApiProvider).book(doctorId: doctor.id, startsAtUtc: slot.startsAtUtc, reason: reason.text);
      ref.invalidate(slotsProvider(id));
      ref.invalidate(patientHomeProvider);
      if (context.mounted) {
        ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Demande envoyée.')));
        context.push('/patient/appointments/${created.id}');
      }
    } on ApiException catch (error) {
      if (context.mounted) {
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(error.message)));
        ref.invalidate(slotsProvider(id));
      }
    } finally {
      reason.dispose();
    }
  }
}
