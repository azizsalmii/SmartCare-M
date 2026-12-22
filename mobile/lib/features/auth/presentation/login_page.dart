import 'package:flutter/foundation.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:smartcare/core/theme/app_colors.dart';
import 'package:smartcare/core/utils/validators.dart';
import 'package:smartcare/features/auth/presentation/session_controller.dart';
import 'package:smartcare/shared/widgets/common.dart';

class LoginPage extends ConsumerStatefulWidget {
  const LoginPage({super.key});

  @override
  ConsumerState<LoginPage> createState() => _LoginPageState();
}

class _OnboardingAccount {
  const _OnboardingAccount(this.role, this.name, this.email, this.password);
  final String role;
  final String name;
  final String email;
  final String password;
}

class _LoginPageState extends ConsumerState<LoginPage> {
  final _form = GlobalKey<FormState>();
  final _email = TextEditingController();
  final _password = TextEditingController();
  var _busy = false;
  var _hidden = true;
  String? _error;

  static const _accounts = [
    _OnboardingAccount('Patient', 'Leïla Benali', 'leila.benali@smartcare.local', 'Patient#2026'),
    _OnboardingAccount('Patient', 'Karim Trabelsi', 'karim.trabelsi@smartcare.local', 'Patient#2026'),
    _OnboardingAccount('Médecin', 'Dr Amira Mansouri', 'amira.mansouri@smartcare.local', 'Doctor#2026'),
    _OnboardingAccount('Médecin', 'Dr Youssef Gharbi', 'youssef.gharbi@smartcare.local', 'Doctor#2026'),
  ];

  @override
  void dispose() {
    _email.dispose();
    _password.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    if (!_form.currentState!.validate()) return;
    setState(() { _busy = true; _error = null; });
    final message = await ref.read(sessionProvider.notifier).login(_email.text, _password.text);
    if (mounted) setState(() { _busy = false; _error = message; });
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      body: DecoratedBox(
        decoration: const BoxDecoration(gradient: AppColors.brand),
        child: SafeArea(
          child: ListView(
            padding: const EdgeInsets.fromLTRB(20, 28, 20, 24),
            children: [
              const Text('SMARTCARE', style: TextStyle(color: AppColors.gold, fontWeight: FontWeight.w700, letterSpacing: 1.6, fontSize: 12)),
              const SizedBox(height: 10),
              const Text('Bon retour.', style: TextStyle(color: Colors.white, fontSize: 36, fontWeight: FontWeight.w700, letterSpacing: -0.8)),
              const SizedBox(height: 8),
              const Text('Votre espace patient ou médecin, au même endroit.', style: TextStyle(color: Color(0xFFD5E7EF), height: 1.4)),
              const SizedBox(height: 24),
              SmartCard(
                child: Form(
                  key: _form,
                  child: Column(
                    children: [
                      TextFormField(
                        controller: _email,
                        keyboardType: TextInputType.emailAddress,
                        autofillHints: const [AutofillHints.email],
                        decoration: const InputDecoration(labelText: 'E-mail', prefixIcon: Icon(Icons.mail_outline)),
                        validator: validateEmail,
                      ),
                      const SizedBox(height: 14),
                      TextFormField(
                        controller: _password,
                        obscureText: _hidden,
                        autofillHints: const [AutofillHints.password],
                        decoration: InputDecoration(
                          labelText: 'Mot de passe',
                          prefixIcon: const Icon(Icons.lock_outline),
                          suffixIcon: IconButton(
                            onPressed: () => setState(() => _hidden = !_hidden),
                            icon: Icon(_hidden ? Icons.visibility_outlined : Icons.visibility_off_outlined),
                          ),
                        ),
                        validator: (value) => (value == null || value.isEmpty) ? 'Mot de passe requis.' : null,
                      ),
                      if (_error != null) ...[
                        const SizedBox(height: 12),
                        Text(_error!, style: const TextStyle(color: AppColors.rejected)),
                      ],
                      const SizedBox(height: 18),
                      SmartButton(label: 'Se connecter', busy: _busy, onPressed: _submit),
                    ],
                  ),
                ),
              ),
              if (kDebugMode) ...[
                const SizedBox(height: 22),
                const Text('Comptes de la clinique', style: TextStyle(color: Colors.white, fontWeight: FontWeight.w700)),
                const SizedBox(height: 4),
                const Text('Touchez un nom pour remplir le formulaire.', style: TextStyle(color: Color(0xFFD5E7EF), fontSize: 13)),
                const SizedBox(height: 10),
                ..._accounts.map((account) => Padding(
                      padding: const EdgeInsets.only(bottom: 8),
                      child: Material(
                        color: Colors.white.withValues(alpha: 0.1),
                        borderRadius: BorderRadius.circular(16),
                        child: InkWell(
                          borderRadius: BorderRadius.circular(16),
                          onTap: () {
                            _email.text = account.email;
                            _password.text = account.password;
                            setState(() => _error = null);
                          },
                          child: Padding(
                            padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 12),
                            child: Row(
                              children: [
                                InitialsAvatar(name: account.name.replaceFirst('Dr ', ''), size: 40),
                                const SizedBox(width: 12),
                                Expanded(
                                  child: Column(
                                    crossAxisAlignment: CrossAxisAlignment.start,
                                    children: [
                                      Text(account.name, style: const TextStyle(color: Colors.white, fontWeight: FontWeight.w700)),
                                      Text('${account.role} · ${account.email}', style: const TextStyle(color: Color(0xFFD5E7EF), fontSize: 12)),
                                    ],
                                  ),
                                ),
                                const Icon(Icons.north_west, color: Colors.white70, size: 16),
                              ],
                            ),
                          ),
                        ),
                      ),
                    )),
              ],
              const SizedBox(height: 8),
              TextButton(onPressed: () => context.go('/register'), child: const Text('Créer un compte patient', style: TextStyle(color: Colors.white))),
            ],
          ),
        ),
      ),
    );
  }
}
