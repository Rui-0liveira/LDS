import 'package:flutter/material.dart';

class ErrorDialog {
  static Future<void> show(
    BuildContext context,
    String message, {
    String title = 'Ocorreu um erro',
  }) async {
    final trimmed = message.trim().isEmpty
        ? 'Algo correu mal. Tente novamente.'
        : message.trim();

    await showDialog<void>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(title),
        content: Text(trimmed),
        actions: [
          TextButton(
            onPressed: () => Navigator.of(ctx).pop(),
            child: const Text('OK'),
          ),
        ],
      ),
    );
  }
}
