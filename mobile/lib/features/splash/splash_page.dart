import 'package:flutter/material.dart';
import 'package:smartcare/core/theme/app_colors.dart';

class SplashPage extends StatelessWidget {
  const SplashPage({super.key});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      body: DecoratedBox(
        decoration: const BoxDecoration(gradient: AppColors.brand),
        child: Stack(
          children: [
            const Positioned(top: -80, right: -40, child: _Glow(size: 220, color: Color(0x3312A39A))),
            const Positioned(bottom: -60, left: -30, child: _Glow(size: 180, color: Color(0x22C6A15B))),
            Center(
              child: Column(
                mainAxisSize: MainAxisSize.min,
                children: [
                  Container(
                    width: 84,
                    height: 84,
                    decoration: BoxDecoration(
                      color: Colors.white.withValues(alpha: 0.12),
                      borderRadius: BorderRadius.circular(28),
                      border: Border.all(color: Colors.white.withValues(alpha: 0.22)),
                    ),
                    child: const Icon(Icons.health_and_safety_outlined, color: Colors.white, size: 42),
                  ),
                  const SizedBox(height: 22),
                  const Text('SmartCare', style: TextStyle(color: Colors.white, fontSize: 36, fontWeight: FontWeight.w700, letterSpacing: -0.8)),
                  const SizedBox(height: 8),
                  const Text('Le soin, avec de la clarté.', style: TextStyle(color: Color(0xFFD5E7EF), fontSize: 16)),
                  const SizedBox(height: 28),
                  const SizedBox(width: 22, height: 22, child: CircularProgressIndicator(strokeWidth: 2, color: AppColors.gold)),
                ],
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _Glow extends StatelessWidget {
  const _Glow({required this.size, required this.color});
  final double size;
  final Color color;

  @override
  Widget build(BuildContext context) {
    return Container(
      width: size,
      height: size,
      decoration: BoxDecoration(shape: BoxShape.circle, color: color),
    );
  }
}
