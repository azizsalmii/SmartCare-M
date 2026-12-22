import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:smartcare/shared/widgets/common.dart';

void main() {
  testWidgets('status pill shows the French label', (tester) async {
    await tester.pumpWidget(const MaterialApp(home: Scaffold(body: StatusPill(status: 'Accepted'))));
    expect(find.text('Accepté'), findsOneWidget);
  });
}
