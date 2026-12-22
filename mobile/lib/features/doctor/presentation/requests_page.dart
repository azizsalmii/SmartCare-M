import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:smartcare/core/network/care_api.dart';
import 'package:smartcare/core/theme/app_colors.dart';
import 'package:smartcare/features/doctor/presentation/doctor_home_page.dart';
import 'package:smartcare/shared/widgets/common.dart';

final requestsProvider = FutureProvider.autoDispose((ref) => ref.watch(careApiProvider).appointments(status: 'Pending', pageSize: 50));

class RequestsPage extends ConsumerWidget {
  const RequestsPage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final requests = ref.watch(requestsProvider);
    return SafeArea(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          const Padding(
            padding: EdgeInsets.fromLTRB(20, 12, 20, 8),
            child: ScreenTitle(title: 'Rendez-vous', subtitle: 'Acceptez ou refusez les demandes en attente.'),
          ),
          Expanded(
            child: requests.when(
              loading: () => const Center(child: CircularProgressIndicator(color: AppColors.teal)),
              error: (error, _) => ErrorPane(message: '$error', onRetry: () => ref.invalidate(requestsProvider)),
              data: (page) => RefreshIndicator(
                onRefresh: () async {
                  ref.invalidate(requestsProvider);
                  ref.invalidate(doctorHomeProvider);
                },
                child: page.items.isEmpty
                    ? ListView(children: const [SizedBox(height: 80), EmptyPane(title: 'Boîte vide', message: 'Aucune demande en attente.')])
                    : ListView.builder(
                        padding: const EdgeInsets.all(20),
                        itemCount: page.items.length,
                        itemBuilder: (_, index) {
                          final item = page.items[index];
                          return AppointmentTile(appointment: item, title: item.patientName, onTap: () => context.push('/doctor/requests/${item.id}'));
                        },
                      ),
              ),
            ),
          ),
        ],
      ),
    );
  }
}
