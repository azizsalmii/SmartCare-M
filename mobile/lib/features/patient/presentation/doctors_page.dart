import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:smartcare/core/network/care_api.dart';
import 'package:smartcare/core/theme/app_colors.dart';
import 'package:smartcare/shared/models/models.dart';
import 'package:smartcare/shared/widgets/care_chrome.dart';
import 'package:smartcare/shared/widgets/common.dart';

final specialtiesProvider = FutureProvider.autoDispose((ref) => ref.watch(careApiProvider).specialties());

final doctorQueryProvider = StateProvider.autoDispose((ref) => (name: '', specialtyId: null as int?));

final doctorListProvider = FutureProvider.autoDispose((ref) {
  final query = ref.watch(doctorQueryProvider);
  return ref.watch(careApiProvider).doctors(name: query.name, specialtyId: query.specialtyId);
});

class DoctorsPage extends ConsumerStatefulWidget {
  const DoctorsPage({super.key});

  @override
  ConsumerState<DoctorsPage> createState() => _DoctorsPageState();
}

class _DoctorsPageState extends ConsumerState<DoctorsPage> {
  final _search = TextEditingController();
  late final SearchDebouncer _debouncer = SearchDebouncer((value) {
    final current = ref.read(doctorQueryProvider);
    ref.read(doctorQueryProvider.notifier).state = (name: value.trim(), specialtyId: current.specialtyId);
  });

  @override
  void dispose() {
    _debouncer.dispose();
    _search.dispose();
    super.dispose();
  }

  void _clear() {
    _search.clear();
    final current = ref.read(doctorQueryProvider);
    ref.read(doctorQueryProvider.notifier).state = (name: '', specialtyId: current.specialtyId);
  }

  @override
  Widget build(BuildContext context) {
    final specialties = ref.watch(specialtiesProvider);
    final doctors = ref.watch(doctorListProvider);
    final query = ref.watch(doctorQueryProvider);
    return SafeArea(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          const Padding(
            padding: EdgeInsets.fromLTRB(20, 12, 20, 0),
            child: Text('ANNUAIRE', style: TextStyle(color: AppColors.tealDeep, fontSize: 12, fontWeight: FontWeight.w700, letterSpacing: 1.4)),
          ),
          const Padding(
            padding: EdgeInsets.fromLTRB(20, 4, 20, 0),
            child: Text('Trouver un médecin', style: TextStyle(fontSize: 30, fontWeight: FontWeight.w700, letterSpacing: -0.7, color: AppColors.ink)),
          ),
          const Padding(
            padding: EdgeInsets.fromLTRB(20, 4, 20, 0),
            child: Text('Choisissez une spécialité, puis un créneau réel.', style: TextStyle(color: AppColors.muted, height: 1.35)),
          ),
          Padding(
            padding: const EdgeInsets.fromLTRB(20, 16, 20, 12),
            child: CareSearchField(controller: _search, onChanged: _debouncer.call, onClear: _clear),
          ),
          SizedBox(
            height: 42,
            child: specialties.when(
              loading: () => const _FilterSkeleton(),
              error: (_, __) => const SizedBox.shrink(),
              data: (items) => ListView(
                scrollDirection: Axis.horizontal,
                padding: const EdgeInsets.symmetric(horizontal: 20),
                children: [
                  SpecialtyPill(label: 'Toutes', selected: query.specialtyId == null, onTap: () => ref.read(doctorQueryProvider.notifier).state = (name: query.name, specialtyId: null)),
                  ...items.map((item) => SpecialtyPill(
                        label: item.name,
                        selected: query.specialtyId == item.id,
                        onTap: () => ref.read(doctorQueryProvider.notifier).state = (name: query.name, specialtyId: item.id),
                      )),
                ],
              ),
            ),
          ),
          Padding(
            padding: const EdgeInsets.fromLTRB(20, 14, 20, 8),
            child: doctors.maybeWhen(
              data: (page) => Text(
                page.totalCount <= 1 ? '${page.totalCount} médecin' : '${page.totalCount} médecins',
                style: const TextStyle(color: AppColors.muted, fontWeight: FontWeight.w600, fontSize: 13),
              ),
              orElse: () => const SizedBox(height: 18),
            ),
          ),
          Expanded(
            child: doctors.when(
              loading: () => const _DoctorSkeleton(),
              error: (error, _) => ErrorPane(message: '$error', onRetry: () => ref.invalidate(doctorListProvider)),
              data: (page) => page.items.isEmpty
                  ? const EmptyPane(title: 'Aucun médecin', message: 'Essayez un autre nom ou une autre spécialité.', icon: Icons.search_off_outlined)
                  : ListView.builder(
                      padding: const EdgeInsets.fromLTRB(20, 0, 20, 24),
                      itemCount: page.items.length,
                      itemBuilder: (_, index) => Reveal(index: index, child: _DoctorCard(doctor: page.items[index])),
                    ),
            ),
          ),
        ],
      ),
    );
  }
}

class _DoctorCard extends StatelessWidget {
  const _DoctorCard({required this.doctor});
  final DoctorCard doctor;

  @override
  Widget build(BuildContext context) {
    final bio = doctor.bio?.trim();
    return Padding(
      padding: const EdgeInsets.only(bottom: 12),
      child: Pressable(
        onTap: () => context.push('/patient/doctors/${doctor.id}'),
        child: SmartCard(
          padding: const EdgeInsets.all(12),
          child: Row(
            children: [
              DoctorPortrait(name: doctor.fullName, id: doctor.id),
              const SizedBox(width: 14),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(doctor.fullName, style: const TextStyle(fontSize: 17, fontWeight: FontWeight.w700, letterSpacing: -0.2)),
                    const SizedBox(height: 2),
                    Text(doctor.specialtyName, style: const TextStyle(color: AppColors.tealDeep, fontWeight: FontWeight.w700)),
                    const SizedBox(height: 8),
                    Row(
                      children: [
                        const Icon(Icons.schedule, size: 15, color: AppColors.muted),
                        const SizedBox(width: 4),
                        Text('${doctor.consultationDurationMinutes} min', style: const TextStyle(color: AppColors.muted, fontSize: 13)),
                      ],
                    ),
                    if (bio != null && bio.isNotEmpty) ...[
                      const SizedBox(height: 6),
                      Text(bio, maxLines: 2, overflow: TextOverflow.ellipsis, style: const TextStyle(color: AppColors.ink, height: 1.35, fontSize: 13)),
                    ],
                  ],
                ),
              ),
              const SizedBox(width: 6),
              const Icon(Icons.arrow_forward_rounded, color: AppColors.blue, size: 20),
            ],
          ),
        ),
      ),
    );
  }
}

class _FilterSkeleton extends StatelessWidget {
  const _FilterSkeleton();

  @override
  Widget build(BuildContext context) {
    return ListView(
      scrollDirection: Axis.horizontal,
      padding: const EdgeInsets.symmetric(horizontal: 20),
      children: const [
        _Bone(width: 72, height: 36, radius: 999),
        SizedBox(width: 8),
        _Bone(width: 110, height: 36, radius: 999),
        SizedBox(width: 8),
        _Bone(width: 96, height: 36, radius: 999),
      ],
    );
  }
}

class _DoctorSkeleton extends StatefulWidget {
  const _DoctorSkeleton();

  @override
  State<_DoctorSkeleton> createState() => _DoctorSkeletonState();
}

class _DoctorSkeletonState extends State<_DoctorSkeleton> with SingleTickerProviderStateMixin {
  late final AnimationController _pulse = AnimationController(vsync: this, duration: const Duration(milliseconds: 900))..repeat(reverse: true);

  @override
  void dispose() {
    _pulse.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return FadeTransition(
      opacity: Tween<double>(begin: 0.45, end: 1).animate(_pulse),
      child: ListView(
        padding: const EdgeInsets.fromLTRB(20, 0, 20, 24),
        children: const [
          _DoctorBone(),
          SizedBox(height: 12),
          _DoctorBone(),
          SizedBox(height: 12),
          _DoctorBone(),
        ],
      ),
    );
  }
}

class _DoctorBone extends StatelessWidget {
  const _DoctorBone();

  @override
  Widget build(BuildContext context) {
    return const SmartCard(
      padding: EdgeInsets.all(12),
      child: Row(
        children: [
          _Bone(width: 86, height: 108, radius: 20),
          SizedBox(width: 14),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                _Bone(width: 140, height: 16, radius: 8),
                SizedBox(height: 8),
                _Bone(width: 96, height: 12, radius: 8),
                SizedBox(height: 12),
                _Bone(width: 70, height: 12, radius: 8),
              ],
            ),
          ),
        ],
      ),
    );
  }
}

class _Bone extends StatelessWidget {
  const _Bone({required this.width, required this.height, required this.radius});
  final double width;
  final double height;
  final double radius;

  @override
  Widget build(BuildContext context) {
    return Container(
      width: width,
      height: height,
      decoration: BoxDecoration(color: const Color(0xFFE7EEF2), borderRadius: BorderRadius.circular(radius)),
    );
  }
}
