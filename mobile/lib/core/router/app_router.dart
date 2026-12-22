import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:smartcare/core/network/dio_client.dart';
import 'package:go_router/go_router.dart';
import 'package:smartcare/features/auth/presentation/login_page.dart';
import 'package:smartcare/features/auth/presentation/register_page.dart';
import 'package:smartcare/features/auth/presentation/session_controller.dart';
import 'package:smartcare/features/doctor/presentation/doctor_home_page.dart';
import 'package:smartcare/features/doctor/presentation/doctor_profile_page.dart';
import 'package:smartcare/features/doctor/presentation/doctor_shell.dart';
import 'package:smartcare/features/doctor/presentation/requests_page.dart';
import 'package:smartcare/features/doctor/presentation/schedule_page.dart';
import 'package:smartcare/features/onboarding/onboarding_page.dart';
import 'package:smartcare/features/patient/presentation/appointment_detail_page.dart';
import 'package:smartcare/features/patient/presentation/appointments_page.dart';
import 'package:smartcare/features/patient/presentation/doctor_detail_page.dart';
import 'package:smartcare/features/patient/presentation/doctors_page.dart';
import 'package:smartcare/features/patient/presentation/notifications_page.dart';
import 'package:smartcare/features/patient/presentation/patient_home_page.dart';
import 'package:smartcare/features/patient/presentation/patient_shell.dart';
import 'package:smartcare/features/patient/presentation/profile_page.dart';
import 'package:smartcare/features/splash/splash_page.dart';

final onboardingDoneProvider = FutureProvider<bool>((ref) => ref.watch(tokenStoreProvider).onboardingDone());

final routerProvider = Provider<GoRouter>((ref) {
  final refresh = ValueNotifier<int>(0);
  ref.listen(sessionProvider, (_, __) => refresh.value++);
  ref.listen(onboardingDoneProvider, (_, __) => refresh.value++);
  ref.onDispose(refresh.dispose);

  return GoRouter(
    initialLocation: '/splash',
    refreshListenable: refresh,
    redirect: (context, state) {
      final session = ref.read(sessionProvider);
      final onboarding = ref.read(onboardingDoneProvider);
      final location = state.matchedLocation;
      final public = location == '/splash' || location == '/onboarding' || location == '/login' || location == '/register';

      if (session.isLoading || onboarding.isLoading) {
        return location == '/splash' ? null : '/splash';
      }
      if (session.hasError) return location == '/login' ? null : '/login';

      final user = session.valueOrNull;
      if (user == null) {
        if (onboarding.valueOrNull != true && location != '/onboarding' && location != '/login' && location != '/register') {
          return '/onboarding';
        }
        if (onboarding.valueOrNull == true && !public) return '/login';
        if (location == '/splash') return onboarding.valueOrNull == true ? '/login' : '/onboarding';
        return null;
      }

      if (user.isPatient && (public || location.startsWith('/doctor') || location == '/unsupported')) return '/patient';
      if (user.isDoctor && (public || location.startsWith('/patient') || location == '/unsupported')) return '/doctor';
      if (!user.isPatient && !user.isDoctor && location != '/unsupported') return '/unsupported';
      return null;
    },
    routes: [
      GoRoute(path: '/splash', builder: (_, __) => const SplashPage()),
      GoRoute(path: '/onboarding', builder: (_, __) => const OnboardingPage()),
      GoRoute(path: '/login', builder: (_, __) => const LoginPage()),
      GoRoute(path: '/register', builder: (_, __) => const RegisterPage()),
      GoRoute(path: '/unsupported', builder: (_, __) => const UnsupportedRolePage()),
      ShellRoute(
        builder: (_, __, child) => PatientShell(child: child),
        routes: [
          GoRoute(path: '/patient', builder: (_, __) => const PatientHomePage()),
          GoRoute(path: '/patient/doctors', builder: (_, __) => const DoctorsPage()),
          GoRoute(path: '/patient/doctors/:id', builder: (_, state) => DoctorDetailPage(id: int.parse(state.pathParameters['id']!))),
          GoRoute(path: '/patient/appointments', builder: (_, __) => const AppointmentsPage()),
          GoRoute(
            path: '/patient/appointments/:id',
            builder: (_, state) => AppointmentDetailPage(id: int.parse(state.pathParameters['id']!)),
          ),
          GoRoute(path: '/patient/notifications', builder: (_, __) => const NotificationsPage()),
          GoRoute(path: '/patient/profile', builder: (_, __) => const ProfilePage()),
        ],
      ),
      ShellRoute(
        builder: (_, __, child) => DoctorShell(child: child),
        routes: [
          GoRoute(path: '/doctor', builder: (_, __) => const DoctorHomePage()),
          GoRoute(path: '/doctor/requests', builder: (_, __) => const RequestsPage()),
          GoRoute(
            path: '/doctor/requests/:id',
            builder: (_, state) => AppointmentDetailPage(id: int.parse(state.pathParameters['id']!), forDoctor: true),
          ),
          GoRoute(path: '/doctor/schedule', builder: (_, __) => const SchedulePage()),
          GoRoute(path: '/doctor/profile', builder: (_, __) => const DoctorProfilePage()),
        ],
      ),
    ],
  );
});

class UnsupportedRolePage extends ConsumerWidget {
  const UnsupportedRolePage({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final user = ref.watch(sessionProvider).valueOrNull;
    return Scaffold(
      body: Center(
        child: Padding(
          padding: const EdgeInsets.all(28),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              Text('Bonjour ${user?.firstName ?? ''}', style: const TextStyle(fontSize: 24, fontWeight: FontWeight.w700)),
              const SizedBox(height: 8),
              const Text('L’espace administrateur se consulte sur le tableau de bord web. Cette application mobile est réservée aux patients et aux médecins.', textAlign: TextAlign.center),
              const SizedBox(height: 20),
              FilledButton(onPressed: () => ref.read(sessionProvider.notifier).logout(), child: const Text('Se déconnecter')),
            ],
          ),
        ),
      ),
    );
  }
}
