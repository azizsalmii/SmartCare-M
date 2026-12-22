import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:smartcare/core/network/api_exception.dart';
import 'package:smartcare/core/network/care_api.dart';
import 'package:smartcare/core/theme/app_colors.dart';
import 'package:smartcare/features/auth/presentation/session_controller.dart';
import 'package:smartcare/shared/widgets/common.dart';

class DoctorProfilePage extends ConsumerStatefulWidget {
  const DoctorProfilePage({super.key});

  @override
  ConsumerState<DoctorProfilePage> createState() => _DoctorProfilePageState();
}

class _DoctorProfilePageState extends ConsumerState<DoctorProfilePage> {
  final _phone = TextEditingController();
  final _bio = TextEditingController();
  var _ready = false;

  @override
  void dispose() {
    _phone.dispose();
    _bio.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final user = ref.watch(sessionProvider).valueOrNull;
    if (user != null && !_ready) {
      _phone.text = user.phone ?? '';
      _bio.text = user.bio ?? '';
      _ready = true;
    }
    return SafeArea(
      child: ListView(
        padding: const EdgeInsets.fromLTRB(20, 16, 20, 24),
        children: [
          const Text('Profil', style: TextStyle(fontSize: 28, fontWeight: FontWeight.w700)),
          Text(user?.fullName ?? '', style: const TextStyle(fontSize: 18)),
          Text(user?.specialtyName ?? '', style: const TextStyle(color: AppColors.teal)),
          const SizedBox(height: 6),
          Text(user?.email ?? '', style: const TextStyle(color: AppColors.muted)),
          if ((user?.licenseNumber ?? '').isNotEmpty) Text('Licence ${user!.licenseNumber}', style: const TextStyle(color: AppColors.muted)),
          const SizedBox(height: 16),
          TextField(controller: _phone, decoration: const InputDecoration(labelText: 'Téléphone')),
          const SizedBox(height: 12),
          TextField(controller: _bio, maxLines: 4, decoration: const InputDecoration(labelText: 'Présentation')),
          const SizedBox(height: 8),
          const Text('La spécialité est gérée par l’administration.', style: TextStyle(color: AppColors.muted, fontSize: 13)),
          const SizedBox(height: 16),
          SmartButton(
            label: 'Enregistrer',
            onPressed: () async {
              try {
                final updated = await ref.read(careApiProvider).updateProfile({
                  'firstName': user?.firstName ?? '',
                  'lastName': user?.lastName ?? '',
                  'phone': _phone.text.trim(),
                  'bio': _bio.text.trim(),
                });
                ref.read(sessionProvider.notifier).replace(updated);
                if (context.mounted) ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Profil mis à jour.')));
              } on ApiException catch (error) {
                if (context.mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(error.message)));
              }
            },
          ),
          TextButton(onPressed: () => ref.read(sessionProvider.notifier).logout(), child: const Text('Se déconnecter')),
        ],
      ),
    );
  }
}
