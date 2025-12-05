/// Simple immutable feed post used on the stand wall.
class FeedPost {
  final String text;
  final DateTime createdAt;

  FeedPost({required this.text, required this.createdAt});

  /// Maps the backend post schema to the UI model.
  factory FeedPost.fromJson(Map<String, dynamic> json) {
    return FeedPost(
      text: json['text'] ?? '',
      createdAt: DateTime.parse(json['createdAt']),
    );
  }
}
