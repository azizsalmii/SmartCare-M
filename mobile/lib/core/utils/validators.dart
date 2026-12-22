String? validateEmail(String? value) {
  final email = value?.trim() ?? '';
  if (email.isEmpty || !email.contains('@') || email.length > 256) {
    return 'Saisissez un e-mail valide.';
  }
  return null;
}

String? validatePassword(String? value) {
  final password = value ?? '';
  if (password.length < 8 || password.length > 128) {
    return '8 caractères minimum.';
  }
  final hasUpper = password.contains(RegExp(r'[A-Z]'));
  final hasLower = password.contains(RegExp(r'[a-z]'));
  final hasDigit = password.contains(RegExp(r'[0-9]'));
  if (!hasUpper || !hasLower || !hasDigit) {
    return 'Une majuscule, une minuscule et un chiffre.';
  }
  return null;
}

String? validateName(String? value) {
  final name = value?.trim() ?? '';
  if (name.isEmpty || name.length > 80) return 'Nom requis.';
  return null;
}
