import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:smartcare/core/network/care_api.dart';
import 'package:smartcare/core/theme/app_colors.dart';
import 'package:smartcare/core/utils/clinic_time.dart';
import 'package:smartcare/features/patient/presentation/patient_home_page.dart';
import 'package:smartcare/shared/widgets/common.dart';

final notificationsProvider = FutureProvider.autoDispose((ref) => ref.watch(careApiProvider).notifications());

class NotificationsPage extends ConsumerWidget {
  const NotificationsPage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final notifications = ref.watch(notificationsProvider);
    return Scaffold(
      appBar: AppBar(title: const Text('Notifications')),
      body: notifications.when(
        loading: () => const Center(child: CircularProgressIndicator(color: AppColors.teal)),
        error: (error, _) => ErrorPane(message: '$error', onRetry: () => ref.invalidate(notificationsProvider)),
        data: (items) => items.isEmpty
            ? const EmptyPane(title: 'Aucune notification', message: 'Les réponses à vos rendez-vous arriveront ici. Les rappels push ne sont pas encore activés.')
            : ListView.separated(
                padding: const EdgeInsets.all(20),
                itemCount: items.length,
                separatorBuilder: (_, __) => const SizedBox(height: 10),
                itemBuilder: (_, index) {
                  final item = items[index];
                  return SmartCard(
                    child: ListTile(
                      contentPadding: EdgeInsets.zero,
                      title: Text(item.title, style: TextStyle(fontWeight: item.isRead ? FontWeight.w500 : FontWeight.w700)),
                      subtitle: Text('${item.body}\n${formatClock(item.createdAtUtc)}'),
                      isThreeLine: true,
                      onTap: item.isRead
                          ? null
                          : () async {
                              await ref.read(careApiProvider).markRead(item.id);
                              ref.invalidate(notificationsProvider);
                              ref.invalidate(patientHomeProvider);
                            },
                    ),
                  );
                },
              ),
      ),
    );
  }
}
