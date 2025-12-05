import 'package:flutter/material.dart';
import 'package:frontoffice/services/api_client.dart';
import 'package:frontoffice/models/post.dart';
import 'package:intl/intl.dart';

/// Displays posts published by a stand.
class StandFeedPage extends StatefulWidget {
  final String standId;

  const StandFeedPage({super.key, required this.standId});

  @override
  State<StandFeedPage> createState() => _StandFeedPageState();
}

/// Handles feed loading and pull-to-refresh interactions.
class _StandFeedPageState extends State<StandFeedPage> {
  final ApiClient _apiClient = ApiClient();
  List<FeedPost> _posts = [];
  bool _isLoading = true;
  String? _error;

  @override
  void initState() {
    super.initState();
    _loadPosts();
  }

  /// Loads the latest posts for the stand.
  Future<void> _loadPosts() async {
    setState(() {
      _isLoading = true;
      _error = null;
    });

    try {
      final posts = await _apiClient.getFeedByStandId(widget.standId);
      setState(() {
        _posts = posts;
        _isLoading = false;
      });
    } catch (e) {
      setState(() {
        _error = 'Erro ao carregar feed: $e';
        _isLoading = false;
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    if (_isLoading) return const Center(child: CircularProgressIndicator());
    if (_error != null) return Center(child: Text(_error!));
    if (_posts.isEmpty) return const Center(child: Text('Nenhum post disponível.'));

    return RefreshIndicator(
      onRefresh: _loadPosts,
      child: ListView.separated(
        padding: const EdgeInsets.all(8),
        itemCount: _posts.length,
        separatorBuilder: (_, __) => const Divider(),
        itemBuilder: (context, index) {
          final post = _posts[index];
          final formatted = DateFormat('dd/MM/yyyy HH:mm').format(post.createdAt.toLocal());
          return ListTile(
            title: Text(post.text),
            subtitle: Text(formatted),
          );
        },
      ),
    );
  }
}
