import 'package:flutter/material.dart';
import 'package:smartcare/core/theme/app_colors.dart';
import 'package:smartcare/core/utils/clinic_time.dart';
import 'package:smartcare/shared/models/models.dart';

class SmartCard extends StatelessWidget {
  const SmartCard({super.key, required this.child, this.padding = const EdgeInsets.all(18)});
  final Widget child;
  final EdgeInsets padding;

  @override
  Widget build(BuildContext context) {
    return Container(
      width: double.infinity,
      padding: padding,
      decoration: BoxDecoration(
        color: AppColors.card,
        borderRadius: BorderRadius.circular(24),
        border: Border.all(color: AppColors.line),
        boxShadow: const [BoxShadow(color: Color(0x0A041826), blurRadius: 18, offset: Offset(0, 8))],
      ),
      child: child,
    );
  }
}

class SmartButton extends StatelessWidget {
  const SmartButton({super.key, required this.label, required this.onPressed, this.busy = false, this.secondary = false});
  final String label;
  final VoidCallback? onPressed;
  final bool busy;
  final bool secondary;

  @override
  Widget build(BuildContext context) {
    final child = busy
        ? const SizedBox(width: 18, height: 18, child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white))
        : Text(label);
    if (secondary) {
      return OutlinedButton(onPressed: busy ? null : onPressed, style: OutlinedButton.styleFrom(minimumSize: const Size.fromHeight(52), shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(16))), child: child);
    }
    return DecoratedBox(
      decoration: BoxDecoration(
        gradient: onPressed == null || busy ? null : AppColors.brand,
        color: onPressed == null || busy ? const Color(0xFF8AA0AD) : null,
        borderRadius: BorderRadius.circular(16),
        boxShadow: const [BoxShadow(color: Color(0x220C5C78), blurRadius: 16, offset: Offset(0, 8))],
      ),
      child: FilledButton(
        onPressed: busy ? null : onPressed,
        style: FilledButton.styleFrom(
          minimumSize: const Size.fromHeight(52),
          backgroundColor: Colors.transparent,
          shadowColor: Colors.transparent,
          shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(16)),
        ),
        child: child,
      ),
    );
  }
}

class StatusPill extends StatelessWidget {
  const StatusPill({super.key, required this.status});
  final String status;

  @override
  Widget build(BuildContext context) {
    final color = switch (status) {
      'Pending' => AppColors.pending,
      'Accepted' => AppColors.accepted,
      'Rejected' => AppColors.rejected,
      'Cancelled' => AppColors.cancelled,
      'Completed' => AppColors.completed,
      'NoShow' => AppColors.noShow,
      _ => AppColors.muted,
    };
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 5),
      decoration: BoxDecoration(color: color.withValues(alpha: 0.12), borderRadius: BorderRadius.circular(999)),
      child: Text(statusLabel(status), style: TextStyle(color: color, fontWeight: FontWeight.w700, fontSize: 12)),
    );
  }
}

class EmptyPane extends StatelessWidget {
  const EmptyPane({super.key, required this.title, required this.message, this.icon = Icons.inbox_outlined});
  final String title;
  final String message;
  final IconData icon;

  @override
  Widget build(BuildContext context) {
    return Center(
      child: Padding(
        padding: const EdgeInsets.all(28),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            Icon(icon, size: 42, color: AppColors.teal),
            const SizedBox(height: 12),
            Text(title, style: const TextStyle(fontSize: 18, fontWeight: FontWeight.w700)),
            const SizedBox(height: 6),
            Text(message, textAlign: TextAlign.center, style: const TextStyle(color: AppColors.muted, height: 1.4)),
          ],
        ),
      ),
    );
  }
}

class ErrorPane extends StatelessWidget {
  const ErrorPane({super.key, required this.message, required this.onRetry});
  final String message;
  final VoidCallback onRetry;

  @override
  Widget build(BuildContext context) {
    return Column(
      mainAxisSize: MainAxisSize.min,
      children: [
        EmptyPane(title: 'Impossible de charger', message: message, icon: Icons.cloud_off_outlined),
        TextButton(onPressed: onRetry, child: const Text('Réessayer')),
      ],
    );
  }
}

class PageState<T> extends StatelessWidget {
  const PageState({super.key, required this.isLoading, required this.error, required this.data, required this.builder, required this.onRetry, this.emptyTitle, this.emptyMessage});
  final bool isLoading;
  final Object? error;
  final T? data;
  final Widget Function(T data) builder;
  final VoidCallback onRetry;
  final String? emptyTitle;
  final String? emptyMessage;

  @override
  Widget build(BuildContext context) {
    if (isLoading) {
      return const Center(child: CircularProgressIndicator(color: AppColors.teal));
    }
    if (error != null) {
      return Column(
        mainAxisAlignment: MainAxisAlignment.center,
        children: [
          ErrorPane(message: '$error', onRetry: onRetry),
          TextButton(onPressed: onRetry, child: const Text('Réessayer')),
        ],
      );
    }
    if (data == null) {
      return EmptyPane(title: emptyTitle ?? 'Rien à afficher', message: emptyMessage ?? '');
    }
    return builder(data as T);
  }
}

class AppointmentTile extends StatelessWidget {
  const AppointmentTile({super.key, required this.appointment, required this.title, required this.onTap});
  final Appointment appointment;
  final String title;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 12),
      child: SmartCard(
        child: InkWell(
          onTap: onTap,
          child: Row(
            children: [
              Container(
                width: 54,
                height: 54,
                alignment: Alignment.center,
                decoration: BoxDecoration(color: AppColors.tealSoft, borderRadius: BorderRadius.circular(16)),
                child: Text(formatClock(appointment.startsAtUtc), style: const TextStyle(fontWeight: FontWeight.w800, color: AppColors.blue)),
              ),
              const SizedBox(width: 14),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(title, style: const TextStyle(fontWeight: FontWeight.w700)),
                    const SizedBox(height: 2),
                    Text(formatClinicMoment(appointment.startsAtUtc, appointment.clinicDate), style: const TextStyle(color: AppColors.muted, fontSize: 13)),
                  ],
                ),
              ),
              StatusPill(status: appointment.status),
            ],
          ),
        ),
      ),
    );
  }
}

String friendlyError(Object error) => error.toString().replaceFirst('ApiException: ', '').replaceFirst('Exception: ', '');

class InitialsAvatar extends StatelessWidget {
  const InitialsAvatar({super.key, required this.name, this.size = 52});
  final String name;
  final double size;

  @override
  Widget build(BuildContext context) {
    final parts = name.trim().split(RegExp(r'\s+')).where((part) => part.isNotEmpty).toList();
    final letters = parts.isEmpty
        ? '?'
        : parts.take(2).map((part) => part[0]).join().toUpperCase();
    const palette = [AppColors.blue, AppColors.tealDeep, Color(0xFF1D4E89), Color(0xFF0F6E6A), Color(0xFF3D5A80)];
    final color = palette[name.codeUnits.fold<int>(0, (sum, unit) => sum + unit) % palette.length];
    return Container(
      width: size,
      height: size,
      alignment: Alignment.center,
      decoration: BoxDecoration(
        color: color,
        borderRadius: BorderRadius.circular(size * 0.34),
        boxShadow: [BoxShadow(color: color.withValues(alpha: 0.28), blurRadius: 12, offset: const Offset(0, 6))],
      ),
      child: Text(letters, style: TextStyle(color: Colors.white, fontWeight: FontWeight.w700, fontSize: size * 0.32)),
    );
  }
}

class ScreenTitle extends StatelessWidget {
  const ScreenTitle({super.key, required this.title, this.subtitle});
  final String title;
  final String? subtitle;

  @override
  Widget build(BuildContext context) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text(title, style: const TextStyle(fontSize: 30, fontWeight: FontWeight.w700, letterSpacing: -0.7)),
        if (subtitle != null) ...[
          const SizedBox(height: 4),
          Text(subtitle!, style: const TextStyle(color: AppColors.muted, height: 1.35)),
        ],
      ],
    );
  }
}
