import 'dart:async';

import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:smartcare/core/config/app_config.dart';
import 'package:smartcare/core/network/api_exception.dart';
import 'package:smartcare/core/storage/token_store.dart';

final sessionExpiredProvider = Provider<SessionExpired>((ref) => SessionExpired());

class SessionExpired {
  final controller = StreamController<void>.broadcast();
  void fire() {
    if (!controller.isClosed) controller.add(null);
  }
}

final tokenStoreProvider = Provider<TokenStore>((ref) => TokenStore(const FlutterSecureStorage()));

final dioProvider = Provider<Dio>((ref) {
  final store = ref.watch(tokenStoreProvider);
  final expired = ref.watch(sessionExpiredProvider);
  final dio = Dio(BaseOptions(
    baseUrl: AppConfig.baseUrl,
    connectTimeout: const Duration(seconds: 12),
    receiveTimeout: const Duration(seconds: 20),
    headers: {'Accept': 'application/json', 'Content-Type': 'application/json'},
  ));

  final refreshDio = Dio(BaseOptions(
    baseUrl: AppConfig.baseUrl,
    connectTimeout: const Duration(seconds: 12),
    receiveTimeout: const Duration(seconds: 20),
    headers: {'Accept': 'application/json', 'Content-Type': 'application/json'},
  ));

  dio.interceptors.add(InterceptorsWrapper(
    onRequest: (options, handler) async {
      final token = await store.readAccess();
      if (token != null && token.isNotEmpty) {
        options.headers['Authorization'] = 'Bearer $token';
      }
      handler.next(options);
    },
    onError: (error, handler) async {
      final path = error.requestOptions.path;
      final status = error.response?.statusCode;
      final alreadyRetried = error.requestOptions.extra['retried'] == true;
      final isAuthCall = path.contains('/api/auth/');
      if (status != 401 || alreadyRetried || isAuthCall) {
        handler.next(error);
        return;
      }

      final refresh = await store.readRefresh();
      if (refresh == null || refresh.isEmpty) {
        await store.clear();
        expired.fire();
        handler.next(error);
        return;
      }

      try {
        final response = await refreshDio.post<Map<String, dynamic>>('/api/auth/refresh', data: {'refreshToken': refresh});
        final body = response.data;
        final access = body?['accessToken'] as String?;
        final nextRefresh = body?['refreshToken'] as String?;
        if (access == null || nextRefresh == null) {
          throw DioException(requestOptions: error.requestOptions, message: 'Refresh invalide');
        }
        await store.save(access, nextRefresh);
        final request = error.requestOptions;
        request.extra['retried'] = true;
        request.headers['Authorization'] = 'Bearer $access';
        final replay = await dio.fetch<dynamic>(request);
        handler.resolve(replay);
      } catch (_) {
        await store.clear();
        expired.fire();
        handler.next(error);
      }
    },
  ));

  ref.onDispose(dio.close);
  ref.onDispose(refreshDio.close);
  return dio;
});

Future<T> guard<T>(Future<T> Function() action) async {
  try {
    return await action();
  } on DioException catch (error) {
    throw ApiException.fromDio(error);
  }
}
