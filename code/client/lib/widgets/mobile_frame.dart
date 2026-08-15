import 'package:flutter/material.dart';

/// Widget reutilizável que fornece um frame visual consistente para telas mobile
/// com header e footer opcionais
class MobileFrame extends StatelessWidget {
  final Widget child;
  final Widget? header;
  final Widget? footer;
  final bool showAppBar;
  final String? title;
  final List<Widget>? actions;
  final Color? backgroundColor;

  const MobileFrame({
    super.key,
    required this.child,
    this.header,
    this.footer,
    this.showAppBar = false,
    this.title,
    this.actions,
    this.backgroundColor,
  });

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      backgroundColor: backgroundColor,
      appBar: showAppBar
          ? AppBar(
              title: title != null ? Text(title!) : null,
              actions: actions,
            )
          : null,
      body: Column(
        children: [
          if (header != null) header!,
          Expanded(child: child),
          if (footer != null) footer!,
        ],
      ),
    );
  }
}





