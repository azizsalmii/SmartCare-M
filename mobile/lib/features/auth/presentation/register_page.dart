import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:smartcare/core/theme/app_colors.dart';
import 'package:smartcare/core/utils/validators.dart';
import 'package:smartcare/features/auth/presentation/session_controller.dart';
import 'package:smartcare/shared/widgets/common.dart';

class RegisterPage extends ConsumerStatefulWidget {
  const RegisterPage({super.key});

  @override
  ConsumerState<RegisterPage> createState() => _RegisterPageState();
}

class _RegisterPageState extends ConsumerState<RegisterPage> {
  final _form = GlobalKey<FormState>();
  final _first = TextEditingController();
  final _last = TextEditingController();
  final _email = TextEditingController();
  final _phone = TextEditingController();
  final _password = TextEditingController();
  var _busy = false;
  String? _error;

  @override
  void dispose() {
    _first.dispose();
    _last.dispose();
    _email.dispose();
    _phone.dispose();
    _password.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    if (!_form.currentState!.validate()) return;
    setState(() { _busy = true; _error = null; });
    final message = await ref.read(sessionProvider.notifier).register({
      'email': _email.text.trim(),
      'password': _password.text,
      'firstName': _first.text.trim(),
      'lastName': _last.text.trim(),
      if (_phone.text.trim().isNotEmpty) 'phone': _phone.text.trim(),
    });
    if (mounted) setState(() { _busy = false; _error = message; });
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      body: DecoratedBox(
        decoration: const BoxDecoration(gradient: AppColors.brand),
        child: SafeArea(
          child: ListView(
        padding: const EdgeInsets.fromLTRB(20, 8, 20, 24),
        children: [
          Align(alignment: Alignment.centerLeft, child: IconButton(onPressed: () => context.go('/login'), icon: const Icon(Icons.arrow_back, color: Colors.white))),
          const Text('Créer un espace', style: TextStyle(color: Colors.white, fontSize: 32, fontWeight: FontWeight.w700, letterSpacing: -0.6)),
          const SizedBox(height: 8),
          const Text('L’inscription ouvre un compte patient.', style: TextStyle(color: Color(0xFFD5E7EF))),
          const SizedBox(height: 20),
          SmartCard(
            child: Form(
              key: _form,
              child: Column(
                children: [
                  TextFormField(controller: _first, decoration: const InputDecoration(labelText: 'Prénom'), validator: validateName),
                  const SizedBox(height: 12),
                  TextFormField(controller: _last, decoration: const InputDecoration(labelText: 'Nom'), validator: validateName),
                  const SizedBox(height: 12),
                  TextFormField(controller: _email, decoration: const InputDecoration(labelText: 'E-mail'), validator: validateEmail),
                  const SizedBox(height: 12),
                  TextFormField(controller: _phone, decoration: const InputDecoration(labelText: 'Téléphone'), keyboardType: TextInputType.phone),
                  const SizedBox(height: 12),
                  TextFormField(controller: _password, obscureText: true, decoration: const InputDecoration(labelText: 'Mot de passe'), validator: validatePassword),
                  if (_error != null) ...[
                    const SizedBox(height: 12),
                    Text(_error!, style: const TextStyle(color: AppColors.rejected)),
                  ],
                  const SizedBox(height: 18),
                  SmartButton(label: 'Créer mon espace', busy: _busy, onPressed: _submit),
                ],
              ),
            ),
          ),
        ],
          ),
        ),
      ),
    );
  }
}
