import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import 'package:smartcare/core/theme/app_colors.dart';
import 'package:smartcare/shared/widgets/care_chrome.dart';

class DoctorShell extends StatelessWidget {
  const DoctorShell({super.key, required this.child});
  final Widget child;

  static const _tabs = [
    CareTab(label: 'Dashboard', icon: Icons.space_dashboard_outlined, activeIcon: Icons.space_dashboard_rounded),
    CareTab(label: 'Rendez-vous', icon: Icons.event_available_outlined, activeIcon: Icons.event_available_rounded),
    CareTab(label: 'Planning', icon: Icons.calendar_month_outlined, activeIcon: Icons.calendar_month_rounded),
    CareTab(label: 'Profil', icon: Icons.person_outline, activeIcon: Icons.person_rounded),
  ];

  int _index(String location) {
    if (location.startsWith('/doctor/requests')) return 1;
    if (location.startsWith('/doctor/schedule')) return 2;
    if (location.startsWith('/doctor/profile')) return 3;
    return 0;
  }

  bool _showBar(String location) => location == '/doctor' || location == '/doctor/requests' || location == '/doctor/schedule' || location == '/doctor/profile';

  @override
  Widget build(BuildContext context) {
    final location = GoRouterState.of(context).uri.path;
    return Scaffold(
      backgroundColor: AppColors.canvas,
      body: CarePageSwitch(location: location, child: child),
      bottomNavigationBar: _showBar(location)
          ? CareNavigationBar(
              index: _index(location),
              tabs: _tabs,
              onSelected: (index) {
                const routes = ['/doctor', '/doctor/requests', '/doctor/schedule', '/doctor/profile'];
                context.go(routes[index]);
              },
            )
          : null,
    );
  }
}
