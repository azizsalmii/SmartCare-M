import 'package:dio/dio.dart';

class ApiException implements Exception {
  const ApiException({required this.message, this.status = 0, this.code});

  final String message;
  final int status;
  final String? code;

  @override
  String toString() => message;

  factory ApiException.fromDio(DioException error) {
    final data = error.response?.data;
    var message = 'Une erreur est survenue.';
    String? code;
    if (data is Map) {
      code = data['code']?.toString();
      final detail = data['detail']?.toString();
      final title = data['title']?.toString();
      message = (detail != null && detail.isNotEmpty) ? detail : (title ?? message);
      final errors = data['errors'];
      if (errors is Map) {
        for (final value in errors.values) {
          if (value is List && value.isNotEmpty) {
            message = value.first.toString();
            break;
          }
        }
      }
    } else if (error.type == DioExceptionType.connectionTimeout ||
        error.type == DioExceptionType.receiveTimeout ||
        error.type == DioExceptionType.connectionError) {
      message = 'Le serveur SmartCare est injoignable.';
    }
    return ApiException(message: message, status: error.response?.statusCode ?? 0, code: code);
  }
}
