class FeedPost {
  final String text;
  final DateTime createdAt;

  FeedPost({required this.text, required this.createdAt});

  factory FeedPost.fromJson(Map<String, dynamic> json) {
    return FeedPost(
      text: json['text'] ?? '',
      createdAt: DateTime.parse(json['createdAt']),
    );
  }
}
