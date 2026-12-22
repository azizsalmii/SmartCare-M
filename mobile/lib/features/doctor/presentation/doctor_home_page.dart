import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:smartcare/core/network/care_api.dart';
import 'package:smartcare/core/theme/app_colors.dart';
import 'package:smartcare/features/auth/presentation/session_controller.dart';
import 'package:smartcare/shared/widgets/common.dart';

final doctorHomeProvider = FutureProvider.autoDispose((ref) async {
  final api = ref.watch(careApiProvider);
  final pending = await api.appointments(status: 'Pending', pageSize: 20);
  final upcoming = await api.appointments(upcoming: true, pageSize: 5);
  final schedule = await api.mySchedule();
  return (pending: pending, upcoming: upcoming, schedule: schedule);
});

class DoctorHomePage extends ConsumerWidget {
  const DoctorHomePage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final user = ref.watch(sessionProvider).valueOrNull;
    final home = ref.watch(doctorHomeProvider);
    return home.when(
      loading: () => const Center(child: CircularProgressIndicator(color: AppColors.teal)),
      error: (error, _) => ErrorPane(message: '$error', onRetry: () => ref.invalidate(doctorHomeProvider)),
      data: (data) => RefreshIndicator(
        color: AppColors.teal,
        onRefresh: () async => ref.invalidate(doctorHomeProvider),
        child: ListView(
          padding: const EdgeInsets.only(bottom: 28),
          children: [
            SafeArea(
              bottom: false,
              child: Padding(
                padding: const EdgeInsets.fromLTRB(22, 12, 22, 0),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    const Text('CABINET', style: TextStyle(color: AppColors.tealDeep, fontSize: 12, fontWeight: FontWeight.w700, letterSpacing: 1.4)),
                    const SizedBox(height: 4),
                    Text('Dr ${user?.lastName ?? ''}', style: const TextStyle(fontSize: 30, fontWeight: FontWeight.w700, letterSpacing: -0.7)),
                    const SizedBox(height: 2),
                    Text(user?.specialtyName ?? 'Médecin', style: const TextStyle(color: AppColors.tealDeep, fontWeight: FontWeight.w600)),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 16),
            Padding(
                padding: const EdgeInsets.symmetric(horizontal: 20),
                child: Row(
                  children: [
                    Expanded(child: _Metric(value: '${data.pending.totalCount}', label: 'En attente', onTap: () => context.go('/doctor/requests'))),
                    const SizedBox(width: 12),
                    Expanded(child: _Metric(value: '${data.upcoming.totalCount}', label: 'À venir', onTap: () => context.go('/doctor/requests'))),
                    const SizedBox(width: 12),
                    Expanded(child: _Metric(value: '${data.schedule.windows.length}', label: 'Plages', onTap: () => context.go('/doctor/schedule'))),
                  ],
                ),
            ),
            Padding(
              padding: const EdgeInsets.symmetric(horizontal: 20),
              child: SmartCard(
                child: Row(
                  children: [
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          const Text('Semaine type', style: TextStyle(fontWeight: FontWeight.w700)),
                          const SizedBox(height: 4),
                          Text('${data.schedule.consultationDurationMinutes} min par consultation.', style: const TextStyle(color: AppColors.muted, height: 1.35)),
                        ],
                      ),
                    ),
                    TextButton(onPressed: () => context.go('/doctor/schedule'), child: const Text('Planning')),
                  ],
                ),
              ),
            ),
            const Padding(
              padding: EdgeInsets.fromLTRB(20, 22, 20, 10),
              child: Text('Prochains rendez-vous', style: TextStyle(fontSize: 18, fontWeight: FontWeight.w700)),
            ),
            if (data.upcoming.items.isEmpty)
              const Padding(padding: EdgeInsets.symmetric(horizontal: 20), child: Text('Rien de planifié.', style: TextStyle(color: AppColors.muted)))
            else
              Padding(
                padding: const EdgeInsets.symmetric(horizontal: 20),
                child: Column(
                  children: data.upcoming.items
                      .map((item) => AppointmentTile(
                            appointment: item,
                            title: item.patientName,
                            onTap: () => context.push('/doctor/requests/${item.id}'),
                          ))
                      .toList(),
                ),
              ),
          ],
        ),
      ),
    );
  }
}

class _Metric extends StatelessWidget {
  const _Metric({required this.value, required this.label, required this.onTap});
  final String value;
  final String label;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return SmartCard(
      padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 16),
      child: InkWell(
        onTap: onTap,
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(value, style: const TextStyle(fontSize: 26, fontWeight: FontWeight.w800, color: AppColors.blue)),
            const SizedBox(height: 2),
            Text(label, style: const TextStyle(color: AppColors.muted, fontSize: 12)),
          ],
        ),
      ),
    );
  }
}
