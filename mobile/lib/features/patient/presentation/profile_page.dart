import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:smartcare/core/network/api_exception.dart';
import 'package:smartcare/core/network/care_api.dart';
import 'package:smartcare/core/theme/app_colors.dart';
import 'package:smartcare/core/utils/validators.dart';
import 'package:smartcare/features/auth/presentation/session_controller.dart';
import 'package:smartcare/shared/widgets/common.dart';

class ProfilePage extends ConsumerStatefulWidget {
  const ProfilePage({super.key});

  @override
  ConsumerState<ProfilePage> createState() => _ProfilePageState();
}

class _ProfilePageState extends ConsumerState<ProfilePage> {
  final _first = TextEditingController();
  final _last = TextEditingController();
  final _phone = TextEditingController();
  final _current = TextEditingController();
  final _next = TextEditingController();
  var _ready = false;
  var _busy = false;

  @override
  void dispose() {
    _first.dispose();
    _last.dispose();
    _phone.dispose();
    _current.dispose();
    _next.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final user = ref.watch(sessionProvider).valueOrNull;
    if (user != null && !_ready) {
      _first.text = user.firstName;
      _last.text = user.lastName;
      _phone.text = user.phone ?? '';
      _ready = true;
    }
    return SafeArea(
      child: ListView(
        padding: const EdgeInsets.fromLTRB(20, 16, 20, 24),
        children: [
          Row(
            children: [
              InitialsAvatar(name: '${user?.firstName ?? ''} ${user?.lastName ?? ''}', size: 58),
              const SizedBox(width: 14),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text('${user?.firstName ?? ''} ${user?.lastName ?? ''}'.trim(), style: const TextStyle(fontSize: 24, fontWeight: FontWeight.w700, letterSpacing: -0.3)),
                    Text(user?.email ?? '', style: const TextStyle(color: AppColors.muted)),
                  ],
                ),
              ),
            ],
          ),
          const SizedBox(height: 16),
          TextField(controller: _first, decoration: const InputDecoration(labelText: 'Prénom')),
          const SizedBox(height: 12),
          TextField(controller: _last, decoration: const InputDecoration(labelText: 'Nom')),
          const SizedBox(height: 12),
          TextField(controller: _phone, decoration: const InputDecoration(labelText: 'Téléphone')),
          const SizedBox(height: 16),
          SmartButton(
            label: 'Enregistrer',
            busy: _busy,
            onPressed: () async {
              if (validateName(_first.text) != null || validateName(_last.text) != null) return;
              setState(() => _busy = true);
              try {
                final updated = await ref.read(careApiProvider).updateProfile({
                  'firstName': _first.text.trim(),
                  'lastName': _last.text.trim(),
                  'phone': _phone.text.trim(),
                  'dateOfBirth': user?.dateOfBirth,
                });
                ref.read(sessionProvider.notifier).replace(updated);
                if (context.mounted) ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Profil mis à jour.')));
              } on ApiException catch (error) {
                if (context.mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(error.message)));
              } finally {
                if (mounted) setState(() => _busy = false);
              }
            },
          ),
          const SizedBox(height: 28),
          const Text('Mot de passe', style: TextStyle(fontSize: 18, fontWeight: FontWeight.w700)),
          const SizedBox(height: 12),
          TextField(controller: _current, obscureText: true, decoration: const InputDecoration(labelText: 'Mot de passe actuel')),
          const SizedBox(height: 12),
          TextField(controller: _next, obscureText: true, decoration: const InputDecoration(labelText: 'Nouveau mot de passe')),
          const SizedBox(height: 16),
          SmartButton(
            label: 'Changer le mot de passe',
            secondary: true,
            onPressed: () async {
              final rule = validatePassword(_next.text);
              if (rule != null) {
                ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(rule)));
                return;
              }
              try {
                await ref.read(careApiProvider).changePassword(_current.text, _next.text);
                await ref.read(sessionProvider.notifier).logout();
              } on ApiException catch (error) {
                if (context.mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(error.message)));
              }
            },
          ),
          const SizedBox(height: 12),
          TextButton(onPressed: () => ref.read(sessionProvider.notifier).logout(), child: const Text('Se déconnecter')),
        ],
      ),
    );
  }
}
