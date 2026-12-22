import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import 'package:smartcare/core/theme/app_colors.dart';
import 'package:smartcare/shared/widgets/care_chrome.dart';

class PatientShell extends StatelessWidget {
  const PatientShell({super.key, required this.child});
  final Widget child;

  static const _tabs = [
    CareTab(label: 'Accueil', icon: Icons.home_outlined, activeIcon: Icons.home_rounded),
    CareTab(label: 'Médecins', icon: Icons.medical_services_outlined, activeIcon: Icons.medical_services_rounded),
    CareTab(label: 'Rendez-vous', icon: Icons.event_note_outlined, activeIcon: Icons.event_note_rounded),
    CareTab(label: 'Profil', icon: Icons.person_outline, activeIcon: Icons.person_rounded),
  ];

  int _index(String location) {
    if (location.startsWith('/patient/doctors')) return 1;
    if (location.startsWith('/patient/appointments')) return 2;
    if (location.startsWith('/patient/profile')) return 3;
    return 0;
  }

  bool _showBar(String location) => location == '/patient' || location == '/patient/doctors' || location == '/patient/appointments' || location == '/patient/profile';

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
                const routes = ['/patient', '/patient/doctors', '/patient/appointments', '/patient/profile'];
                context.go(routes[index]);
              },
            )
          : null,
    );
  }
}
