import 'package:flutter/material.dart';

abstract final class AppColors {
  static const ink = Color(0xFF071E33);
  static const blue = Color(0xFF0C5C78);
  static const blueDeep = Color(0xFF041826);
  static const teal = Color(0xFF12A39A);
  static const tealDeep = Color(0xFF0B7C78);
  static const tealSoft = Color(0xFFE6F7F6);
  static const gold = Color(0xFFC6A15B);
  static const canvas = Color(0xFFF3F6F8);
  static const card = Colors.white;
  static const line = Color(0xFFE4ECF1);
  static const muted = Color(0xFF5C7282);

  static const brand = LinearGradient(
    begin: Alignment.topLeft,
    end: Alignment.bottomRight,
    colors: [Color(0xFF062033), Color(0xFF0C5C78), Color(0xFF128A86)],
  );
  static const pending = Color(0xFFB7791F);
  static const accepted = Color(0xFF0F7B6C);
  static const rejected = Color(0xFFB42318);
  static const cancelled = Color(0xFF667085);
  static const completed = Color(0xFF175CD3);
  static const noShow = Color(0xFFB54708);
}
