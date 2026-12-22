import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:smartcare/core/network/dio_client.dart';
import 'package:smartcare/core/router/app_router.dart';
import 'package:smartcare/core/theme/app_colors.dart';
import 'package:smartcare/shared/widgets/common.dart';

class OnboardingPage extends ConsumerStatefulWidget {
  const OnboardingPage({super.key});

  @override
  ConsumerState<OnboardingPage> createState() => _OnboardingPageState();
}

class _OnboardingPageState extends ConsumerState<OnboardingPage> {
  final _page = PageController();
  int _index = 0;

  static const _slides = [
    (Icons.calendar_month_outlined, 'Un rendez-vous clair', 'Choisissez un médecin, un créneau réel, et suivez la réponse au même endroit.'),
    (Icons.medical_services_outlined, 'Un cabinet organisé', 'Le médecin accepte, refuse et tient son planning sans quitter l’application.'),
    (Icons.verified_user_outlined, 'Une session protégée', 'L’accès reste sur l’appareil. Le serveur décide toujours de ce que vous pouvez voir.'),
  ];

  Future<void> _finish() async {
    await ref.read(tokenStoreProvider).markOnboardingDone();
    ref.invalidate(onboardingDoneProvider);
    if (mounted) context.go('/login');
  }

  @override
  void dispose() {
    _page.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      body: DecoratedBox(
        decoration: const BoxDecoration(gradient: AppColors.brand),
        child: SafeArea(
          child: Column(
            children: [
              Align(
                alignment: Alignment.centerRight,
                child: TextButton(onPressed: _finish, child: const Text('Passer', style: TextStyle(color: Colors.white))),
              ),
              Expanded(
                child: PageView.builder(
                  controller: _page,
                  itemCount: _slides.length,
                  onPageChanged: (value) => setState(() => _index = value),
                  itemBuilder: (_, index) {
                    final slide = _slides[index];
                    return Padding(
                      padding: const EdgeInsets.symmetric(horizontal: 28),
                      child: Column(
                        mainAxisAlignment: MainAxisAlignment.center,
                        children: [
                          Container(
                            width: 108,
                            height: 108,
                            decoration: BoxDecoration(
                              color: Colors.white.withValues(alpha: 0.12),
                              borderRadius: BorderRadius.circular(36),
                              border: Border.all(color: Colors.white.withValues(alpha: 0.2)),
                            ),
                            child: Icon(slide.$1, size: 46, color: Colors.white),
                          ),
                          const SizedBox(height: 28),
                          Text(slide.$2, textAlign: TextAlign.center, style: const TextStyle(color: Colors.white, fontSize: 32, fontWeight: FontWeight.w700, letterSpacing: -0.6)),
                          const SizedBox(height: 12),
                          Text(slide.$3, textAlign: TextAlign.center, style: const TextStyle(color: Color(0xFFD5E7EF), height: 1.5, fontSize: 16)),
                        ],
                      ),
                    );
                  },
                ),
              ),
              Row(
                mainAxisAlignment: MainAxisAlignment.center,
                children: List.generate(_slides.length, (index) => AnimatedContainer(
                  duration: const Duration(milliseconds: 220),
                  width: index == _index ? 22 : 8,
                  height: 8,
                  margin: const EdgeInsets.symmetric(horizontal: 3),
                  decoration: BoxDecoration(color: index == _index ? AppColors.gold : Colors.white24, borderRadius: BorderRadius.circular(8)),
                )),
              ),
              Padding(
                padding: const EdgeInsets.fromLTRB(24, 22, 24, 20),
                child: SmartButton(
                  label: _index == _slides.length - 1 ? 'Commencer' : 'Continuer',
                  onPressed: () {
                    if (_index == _slides.length - 1) {
                      _finish();
                    } else {
                      _page.nextPage(duration: const Duration(milliseconds: 320), curve: Curves.easeOutCubic);
                    }
                  },
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
