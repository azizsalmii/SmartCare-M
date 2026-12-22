import 'dart:async';

import 'package:flutter/material.dart';
import 'package:smartcare/core/theme/app_colors.dart';

class DoctorPortrait extends StatelessWidget {
  const DoctorPortrait({
    super.key,
    required this.name,
    required this.id,
    this.width = 86,
    this.height = 108,
    this.radius = 20,
  });

  final String name;
  final int id;
  final double width;
  final double height;
  final double radius;

  static const _known = <String, String>{
    'mansouri': 'assets/portraits/amira.jpg',
    'gharbi': 'assets/portraits/youssef.jpg',
    'mejri': 'assets/portraits/sarah.jpg',
    'cherif': 'assets/portraits/nadia.jpg',
  };

  static const _gallery = [
    'assets/portraits/amira.jpg',
    'assets/portraits/youssef.jpg',
    'assets/portraits/sarah.jpg',
    'assets/portraits/nadia.jpg',
  ];

  String get asset {
    final key = name.toLowerCase();
    for (final entry in _known.entries) {
      if (key.contains(entry.key)) return entry.value;
    }
    final index = id < 0 ? 0 : id % _gallery.length;
    return _gallery[index];
  }

  @override
  Widget build(BuildContext context) {
    return ClipRRect(
      borderRadius: BorderRadius.circular(radius),
      child: Image.asset(
        asset,
        width: width,
        height: height,
        fit: BoxFit.cover,
        semanticLabel: 'Portrait de $name',
      ),
    );
  }
}

class CareTab {
  const CareTab({required this.label, required this.icon, required this.activeIcon});
  final String label;
  final IconData icon;
  final IconData activeIcon;
}

class CareNavigationBar extends StatelessWidget {
  const CareNavigationBar({super.key, required this.index, required this.tabs, required this.onSelected});
  final int index;
  final List<CareTab> tabs;
  final ValueChanged<int> onSelected;

  @override
  Widget build(BuildContext context) {
    return DecoratedBox(
      decoration: const BoxDecoration(
        color: Colors.white,
        border: Border(top: BorderSide(color: AppColors.line)),
        boxShadow: [BoxShadow(color: Color(0x08041826), blurRadius: 18, offset: Offset(0, -6))],
      ),
      child: SafeArea(
        top: false,
        child: SizedBox(
          height: 64,
          child: Row(
            children: [
              for (var i = 0; i < tabs.length; i++)
                Expanded(
                  child: _CareTabButton(
                    tab: tabs[i],
                    selected: i == index,
                    onTap: () => onSelected(i),
                  ),
                ),
            ],
          ),
        ),
      ),
    );
  }
}

class _CareTabButton extends StatelessWidget {
  const _CareTabButton({required this.tab, required this.selected, required this.onTap});
  final CareTab tab;
  final bool selected;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final color = selected ? AppColors.blue : AppColors.muted;
    return InkWell(
      onTap: onTap,
      child: Column(
        mainAxisAlignment: MainAxisAlignment.center,
        children: [
          AnimatedContainer(
            duration: const Duration(milliseconds: 220),
            curve: Curves.easeOutCubic,
            padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 4),
            decoration: BoxDecoration(
              color: selected ? AppColors.tealSoft : Colors.transparent,
              borderRadius: BorderRadius.circular(999),
            ),
            child: Icon(selected ? tab.activeIcon : tab.icon, size: 22, color: color),
          ),
          const SizedBox(height: 2),
          Text(tab.label, style: TextStyle(fontSize: 11, fontWeight: selected ? FontWeight.w700 : FontWeight.w500, color: color)),
        ],
      ),
    );
  }
}

class CarePageSwitch extends StatelessWidget {
  const CarePageSwitch({super.key, required this.location, required this.child});
  final String location;
  final Widget child;

  @override
  Widget build(BuildContext context) {
    return AnimatedSwitcher(
      duration: const Duration(milliseconds: 280),
      switchInCurve: Curves.easeOutCubic,
      switchOutCurve: Curves.easeInCubic,
      transitionBuilder: (child, animation) {
        final offset = Tween<Offset>(begin: const Offset(0, 0.02), end: Offset.zero).animate(animation);
        return FadeTransition(opacity: animation, child: SlideTransition(position: offset, child: child));
      },
      child: KeyedSubtree(key: ValueKey(location), child: child),
    );
  }
}

class CareSearchField extends StatelessWidget {
  const CareSearchField({super.key, required this.controller, required this.onChanged, required this.onClear, this.hint = 'Nom du médecin'});
  final TextEditingController controller;
  final ValueChanged<String> onChanged;
  final VoidCallback onClear;
  final String hint;

  @override
  Widget build(BuildContext context) {
    return ListenableBuilder(
      listenable: controller,
      builder: (context, _) {
        return TextField(
          controller: controller,
          onChanged: onChanged,
          textInputAction: TextInputAction.search,
          decoration: InputDecoration(
            hintText: hint,
            prefixIcon: const Icon(Icons.search, color: AppColors.blue),
            suffixIcon: controller.text.isEmpty
                ? null
                : IconButton(onPressed: onClear, icon: const Icon(Icons.close, size: 18)),
            filled: true,
            fillColor: Colors.white,
            contentPadding: const EdgeInsets.symmetric(horizontal: 16, vertical: 16),
          ),
        );
      },
    );
  }
}

class SpecialtyPill extends StatelessWidget {
  const SpecialtyPill({super.key, required this.label, required this.selected, required this.onTap});
  final String label;
  final bool selected;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.only(right: 8),
      child: Material(
        color: Colors.transparent,
        child: InkWell(
          onTap: onTap,
          borderRadius: BorderRadius.circular(999),
          child: AnimatedContainer(
            duration: const Duration(milliseconds: 220),
            curve: Curves.easeOutCubic,
            padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 9),
            decoration: BoxDecoration(
              color: selected ? AppColors.blue : Colors.white,
              borderRadius: BorderRadius.circular(999),
              border: Border.all(color: selected ? AppColors.blue : AppColors.line),
            ),
            child: Text(
              label,
              style: TextStyle(color: selected ? Colors.white : AppColors.ink, fontWeight: FontWeight.w600, fontSize: 13),
            ),
          ),
        ),
      ),
    );
  }
}

class Reveal extends StatelessWidget {
  const Reveal({super.key, required this.index, required this.child});
  final int index;
  final Widget child;

  @override
  Widget build(BuildContext context) {
    return TweenAnimationBuilder<double>(
      tween: Tween(begin: 0, end: 1),
      duration: Duration(milliseconds: 320 + (index.clamp(0, 6) * 50)),
      curve: Curves.easeOutCubic,
      builder: (context, value, child) => Opacity(
        opacity: value,
        child: Transform.translate(offset: Offset(0, (1 - value) * 12), child: child),
      ),
      child: child,
    );
  }
}

class Pressable extends StatefulWidget {
  const Pressable({super.key, required this.onTap, required this.child});
  final VoidCallback onTap;
  final Widget child;

  @override
  State<Pressable> createState() => _PressableState();
}

class _PressableState extends State<Pressable> {
  var _down = false;

  @override
  Widget build(BuildContext context) {
    return GestureDetector(
      onTapDown: (_) => setState(() => _down = true),
      onTapCancel: () => setState(() => _down = false),
      onTapUp: (_) => setState(() => _down = false),
      onTap: widget.onTap,
      child: AnimatedScale(
        scale: _down ? 0.985 : 1,
        duration: const Duration(milliseconds: 120),
        curve: Curves.easeOut,
        child: widget.child,
      ),
    );
  }
}

class SearchDebouncer {
  SearchDebouncer(this.onFire);
  final ValueChanged<String> onFire;
  Timer? _timer;

  void call(String value) {
    _timer?.cancel();
    _timer = Timer(const Duration(milliseconds: 280), () => onFire(value));
  }

  void dispose() => _timer?.cancel();
}
