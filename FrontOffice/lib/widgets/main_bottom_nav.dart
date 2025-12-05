import 'package:flutter/material.dart';

/// Items exposed by the persistent bottom navigation bar.
enum MainBottomNavItem { home, map, account }

/// Rounded navigation bar used across the app screens.
class MainBottomNav extends StatelessWidget {
  final MainBottomNavItem currentItem;
  final ValueChanged<MainBottomNavItem> onItemSelected;

  const MainBottomNav({
    super.key,
    required this.currentItem,
    required this.onItemSelected,
  });

  static const _backgroundColor = Color(0xFFF3ECFB);
  static const _selectedColor = Color(0xFF1F1F1F);
  static const _unselectedColor = Color(0xFF9D95B3);

  @override
  Widget build(BuildContext context) {
    return Container(
      decoration: const BoxDecoration(
        color: _backgroundColor,
        borderRadius: BorderRadius.only(
          topLeft: Radius.circular(24),
          topRight: Radius.circular(24),
        ),
        boxShadow: [
          BoxShadow(
            color: Colors.black12,
            offset: Offset(0, -2),
            blurRadius: 8,
          ),
        ],
      ),
      child: SafeArea(
        top: false,
        child: Padding(
          padding: const EdgeInsets.symmetric(horizontal: 24, vertical: 10),
          child: Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              _NavButton(
                icon: Icons.home_filled,
                label: 'Pagina inicial',
                selected: currentItem == MainBottomNavItem.home,
                onTap: () => onItemSelected(MainBottomNavItem.home),
              ),
              _NavButton(
                icon: Icons.map_outlined,
                label: 'Mapa',
                selected: currentItem == MainBottomNavItem.map,
                onTap: () => onItemSelected(MainBottomNavItem.map),
              ),
              _NavButton(
                icon: Icons.person_outline,
                label: 'Conta',
                selected: currentItem == MainBottomNavItem.account,
                onTap: () => onItemSelected(MainBottomNavItem.account),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

/// Internal button used for each nav entry.
class _NavButton extends StatelessWidget {
  final IconData icon;
  final String label;
  final bool selected;
  final VoidCallback onTap;

  const _NavButton({
    required this.icon,
    required this.label,
    required this.selected,
    required this.onTap,
  });

  @override
  Widget build(BuildContext context) {
    final labelColor = selected
        ? MainBottomNav._selectedColor
        : MainBottomNav._unselectedColor;

    return GestureDetector(
      onTap: onTap,
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          Container(
            padding: const EdgeInsets.all(10),
            decoration: BoxDecoration(
              color: selected ? MainBottomNav._selectedColor : Colors.transparent,
              borderRadius: BorderRadius.circular(14),
            ),
            child: Icon(
              icon,
              color: selected ? Colors.white : labelColor,
            ),
          ),
          const SizedBox(height: 6),
          Text(
            label,
            style: TextStyle(
              color: labelColor,
              fontSize: 12,
              fontWeight: selected ? FontWeight.w600 : FontWeight.w400,
            ),
          ),
        ],
      ),
    );
  }
}
