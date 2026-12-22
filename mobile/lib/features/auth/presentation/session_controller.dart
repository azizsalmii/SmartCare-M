import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:smartcare/core/network/api_exception.dart';
import 'package:smartcare/core/network/care_api.dart';
import 'package:smartcare/core/network/dio_client.dart';
import 'package:smartcare/shared/models/models.dart';

final sessionProvider = AsyncNotifierProvider<SessionController, UserProfile?>(SessionController.new);

class SessionController extends AsyncNotifier<UserProfile?> {
  @override
  Future<UserProfile?> build() async {
    final expired = ref.watch(sessionExpiredProvider);
    final subscription = expired.controller.stream.listen((_) {
      state = const AsyncData(null);
    });
    ref.onDispose(subscription.cancel);

    final store = ref.watch(tokenStoreProvider);
    final access = await store.readAccess();
    if (access == null || access.isEmpty) return null;
    try {
      return await ref.watch(careApiProvider).me();
    } on ApiException catch (error) {
      if (error.status == 401) {
        await store.clear();
        return null;
      }
      rethrow;
    }
  }

  Future<String?> login(String email, String password) async {
    state = const AsyncLoading();
    try {
      final session = await ref.read(careApiProvider).login(email.trim(), password);
      state = AsyncData(session.user);
      return null;
    } on ApiException catch (error) {
      state = const AsyncData(null);
      return error.message;
    }
  }

  Future<String?> register(Map<String, dynamic> body) async {
    state = const AsyncLoading();
    try {
      final session = await ref.read(careApiProvider).register(body);
      state = AsyncData(session.user);
      return null;
    } on ApiException catch (error) {
      state = const AsyncData(null);
      return error.message;
    }
  }

  Future<void> logout() async {
    await ref.read(careApiProvider).logout();
    state = const AsyncData(null);
  }

  void replace(UserProfile user) => state = AsyncData(user);
}
