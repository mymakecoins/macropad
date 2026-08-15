import 'page_config.dart';

class Profile {
  final String id;
  final String name;
  final String? description;
  final List<PageConfig> pages;
  final String currentPageId;

  Profile({
    required this.id,
    required this.name,
    this.description,
    this.pages = const [],
    String? currentPageId,
  }) : currentPageId = currentPageId ?? (pages.isNotEmpty ? pages.first.id : '');

  factory Profile.fromJson(Map<String, dynamic> json) {
    final pages = (json['pages'] as List<dynamic>?)
            ?.map((e) => PageConfig.fromJson(e as Map<String, dynamic>))
            .toList() ??
        [];
    
    return Profile(
      id: json['id'] as String,
      name: json['name'] as String,
      description: json['description'] as String?,
      pages: pages,
      currentPageId: json['currentPageId'] as String?,
    );
  }

  Map<String, dynamic> toJson() {
    return {
      'id': id,
      'name': name,
      'description': description,
      'pages': pages.map((e) => e.toJson()).toList(),
      'currentPageId': currentPageId,
    };
  }

  Profile copyWith({
    String? id,
    String? name,
    String? description,
    List<PageConfig>? pages,
    String? currentPageId,
  }) {
    return Profile(
      id: id ?? this.id,
      name: name ?? this.name,
      description: description ?? this.description,
      pages: pages ?? this.pages,
      currentPageId: currentPageId ?? this.currentPageId,
    );
  }

  PageConfig? getCurrentPage() {
    return pages.firstWhere(
      (page) => page.id == currentPageId,
      orElse: () => pages.isNotEmpty ? pages.first : PageConfig(
        id: '',
        name: 'Empty',
        rows: 3,
        columns: 3,
      ),
    );
  }
}

