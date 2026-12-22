import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:smartcare/core/network/care_api.dart';
import 'package:smartcare/core/theme/app_colors.dart';
import 'package:smartcare/core/utils/clinic_time.dart';
import 'package:smartcare/features/auth/presentation/session_controller.dart';
import 'package:smartcare/shared/widgets/care_chrome.dart';
import 'package:smartcare/shared/widgets/common.dart';

final patientHomeProvider = FutureProvider.autoDispose((ref) async {
  final api = ref.watch(careApiProvider);
  final upcoming = await api.appointments(upcoming: true, pageSize: 5);
  final doctors = await api.doctors();
  final unread = await api.notifications(unreadOnly: true);
  return (upcoming: upcoming, doctors: doctors, unread: unread.length);
});

class PatientHomePage extends ConsumerWidget {
  const PatientHomePage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final user = ref.watch(sessionProvider).valueOrNull;
    final home = ref.watch(patientHomeProvider);
    return home.when(
      loading: () => const Center(child: CircularProgressIndicator(color: AppColors.teal)),
      error: (error, _) => ErrorPane(message: '$error', onRetry: () => ref.invalidate(patientHomeProvider)),
      data: (data) {
        final next = data.upcoming.items.isEmpty ? null : data.upcoming.items.first;
        return RefreshIndicator(
          color: AppColors.teal,
          onRefresh: () async => ref.invalidate(patientHomeProvider),
          child: ListView(
            padding: const EdgeInsets.only(bottom: 28),
            children: [
              SafeArea(
                bottom: false,
                child: Padding(
                  padding: const EdgeInsets.fromLTRB(20, 8, 12, 0),
                  child: Row(
                    children: [
                      Expanded(
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            const Text('ESPACE PATIENT', style: TextStyle(color: AppColors.tealDeep, fontSize: 12, fontWeight: FontWeight.w700, letterSpacing: 1.4)),
                            const SizedBox(height: 4),
                            Text('Bonjour ${user?.firstName ?? ''}', style: const TextStyle(fontSize: 30, fontWeight: FontWeight.w700, letterSpacing: -0.7)),
                          ],
                        ),
                      ),
                      IconButton(
                        onPressed: () => context.push('/patient/notifications'),
                        icon: Badge(
                          isLabelVisible: data.unread > 0,
                          label: Text('${data.unread}'),
                          child: const Icon(Icons.notifications_none),
                        ),
                      ),
                    ],
                  ),
                ),
              ),
              const SizedBox(height: 8),
              Padding(
                  padding: const EdgeInsets.symmetric(horizontal: 20),
                  child: SmartCard(
                    child: next == null
                        ? Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              const Text('Prochain rendez-vous', style: TextStyle(fontWeight: FontWeight.w700, fontSize: 16)),
                              const SizedBox(height: 6),
                              const Text('Aucun rendez-vous à venir. Les médecins de la clinique ont des créneaux ouverts.', style: TextStyle(color: AppColors.muted, height: 1.4)),
                              const SizedBox(height: 14),
                              SmartButton(label: 'Trouver un médecin', onPressed: () => context.go('/patient/doctors')),
                            ],
                          )
                        : InkWell(
                            onTap: () => context.push('/patient/appointments/${next.id}'),
                            child: Row(
                              children: [
                                DoctorPortrait(name: next.doctorName, id: next.doctorId, width: 64, height: 80, radius: 16),
                                const SizedBox(width: 14),
                                Expanded(
                                  child: Column(
                                    crossAxisAlignment: CrossAxisAlignment.start,
                                    children: [
                                      const Text('Prochain rendez-vous', style: TextStyle(color: AppColors.muted, fontSize: 12, fontWeight: FontWeight.w600)),
                                      const SizedBox(height: 2),
                                      Text(next.doctorName, style: const TextStyle(fontSize: 18, fontWeight: FontWeight.w700)),
                                      Text(next.specialtyName, style: const TextStyle(color: AppColors.teal, fontWeight: FontWeight.w600)),
                                      const SizedBox(height: 6),
                                      Text(formatClinicMoment(next.startsAtUtc, next.clinicDate), style: const TextStyle(fontSize: 13)),
                                    ],
                                  ),
                                ),
                                StatusPill(status: next.status),
                              ],
                            ),
                          ),
                  ),
                ),
              Padding(
                padding: const EdgeInsets.fromLTRB(20, 0, 20, 0),
                child: Row(
                  children: [
                    Expanded(child: _Quick(icon: Icons.search, label: 'Médecins', onTap: () => context.go('/patient/doctors'))),
                    const SizedBox(width: 12),
                    Expanded(child: _Quick(icon: Icons.event_note_outlined, label: 'Rendez-vous', onTap: () => context.go('/patient/appointments'))),
                    const SizedBox(width: 12),
                    Expanded(child: _Quick(icon: Icons.person_outline, label: 'Profil', onTap: () => context.go('/patient/profile'))),
                  ],
                ),
              ),
              const Padding(
                padding: EdgeInsets.fromLTRB(20, 22, 20, 12),
                child: Text('Médecins disponibles', style: TextStyle(fontSize: 18, fontWeight: FontWeight.w700)),
              ),
              if (data.doctors.items.isEmpty)
                const Padding(padding: EdgeInsets.symmetric(horizontal: 20), child: Text('Aucun médecin actif pour le moment.', style: TextStyle(color: AppColors.muted)))
              else
                SizedBox(
                  height: 168,
                  child: ListView.separated(
                    scrollDirection: Axis.horizontal,
                    padding: const EdgeInsets.symmetric(horizontal: 20),
                    itemCount: data.doctors.items.length,
                    separatorBuilder: (_, __) => const SizedBox(width: 12),
                    itemBuilder: (_, index) {
                      final doctor = data.doctors.items[index];
                      return SizedBox(
                        width: 210,
                        child: SmartCard(
                          padding: const EdgeInsets.all(16),
                          child: InkWell(
                            onTap: () => context.push('/patient/doctors/${doctor.id}'),
                            child: Column(
                              crossAxisAlignment: CrossAxisAlignment.start,
                              children: [
                                DoctorPortrait(name: doctor.fullName, id: doctor.id, width: 52, height: 64, radius: 16),
                                const Spacer(),
                                Text(doctor.fullName, maxLines: 1, overflow: TextOverflow.ellipsis, style: const TextStyle(fontWeight: FontWeight.w700)),
                                const SizedBox(height: 2),
                                Text(doctor.specialtyName, style: const TextStyle(color: AppColors.teal, fontWeight: FontWeight.w600, fontSize: 13)),
                                Text('${doctor.consultationDurationMinutes} min', style: const TextStyle(color: AppColors.muted, fontSize: 12)),
                              ],
                            ),
                          ),
                        ),
                      );
                    },
                  ),
                ),
            ],
          ),
        );
      },
    );
  }
}

class _Quick extends StatelessWidget {
  const _Quick({required this.icon, required this.label, required this.onTap});
  final IconData icon;
  final String label;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return SmartCard(
      padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 14),
      child: InkWell(
        onTap: onTap,
        child: Column(
          children: [
            Container(
              width: 36,
              height: 36,
              decoration: BoxDecoration(color: AppColors.tealSoft, borderRadius: BorderRadius.circular(12)),
              child: Icon(icon, color: AppColors.tealDeep, size: 20),
            ),
            const SizedBox(height: 8),
            Text(label, textAlign: TextAlign.center, style: const TextStyle(fontWeight: FontWeight.w700, fontSize: 12)),
          ],
        ),
      ),
    );
  }
}
