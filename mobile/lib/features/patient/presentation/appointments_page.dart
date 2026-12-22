import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:smartcare/core/network/care_api.dart';
import 'package:smartcare/core/theme/app_colors.dart';
import 'package:smartcare/shared/widgets/care_chrome.dart';
import 'package:smartcare/shared/widgets/common.dart';

final appointmentFilterProvider = StateProvider.autoDispose<String?>((ref) => null);

final appointmentListProvider = FutureProvider.autoDispose((ref) {
  final status = ref.watch(appointmentFilterProvider);
  return ref.watch(careApiProvider).appointments(status: status, pageSize: 50);
});

class AppointmentsPage extends ConsumerWidget {
  const AppointmentsPage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final selected = ref.watch(appointmentFilterProvider);
    final list = ref.watch(appointmentListProvider);
    const filters = <(String?, String)>[
      (null, 'Tous'),
      ('Pending', 'Attente'),
      ('Accepted', 'Acceptés'),
      ('Completed', 'Terminés'),
      ('Cancelled', 'Annulés'),
    ];
    return SafeArea(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          const Padding(
            padding: EdgeInsets.fromLTRB(20, 12, 20, 12),
            child: ScreenTitle(title: 'Rendez-vous', subtitle: 'Suivez vos demandes, confirmations et l’historique.'),
          ),
          SizedBox(
            height: 42,
            child: ListView(
              scrollDirection: Axis.horizontal,
              padding: const EdgeInsets.symmetric(horizontal: 20),
              children: filters.map((filter) => SpecialtyPill(
                label: filter.$2,
                selected: selected == filter.$1,
                onTap: () => ref.read(appointmentFilterProvider.notifier).state = filter.$1,
              )).toList(),
            ),
          ),
          Expanded(
            child: list.when(
              loading: () => const Center(child: CircularProgressIndicator(color: AppColors.teal)),
              error: (error, _) => ErrorPane(message: '$error', onRetry: () => ref.invalidate(appointmentListProvider)),
              data: (page) => page.items.isEmpty
                  ? const EmptyPane(title: 'Aucun rendez-vous', message: 'Vos demandes et votre historique apparaîtront ici.')
                  : ListView.builder(
                      padding: const EdgeInsets.fromLTRB(20, 8, 20, 20),
                      itemCount: page.items.length,
                      itemBuilder: (_, index) {
                        final item = page.items[index];
                        return AppointmentTile(appointment: item, title: item.doctorName, onTap: () => context.push('/patient/appointments/${item.id}'));
                      },
                    ),
            ),
          ),
        ],
      ),
    );
  }
}
