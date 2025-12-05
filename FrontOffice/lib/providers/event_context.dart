import 'dart:convert';
import 'package:flutter/foundation.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:frontoffice/models/event.dart';

/// Persists and exposes the currently selected event for the session.
class EventContext extends ChangeNotifier {
  Event? _selectedEvent;
  static const String _storageKey = 'selected_event';

  Event? get selectedEvent => _selectedEvent;

  EventContext() {
    _loadSelectedEvent();
  }

  /// Loads the previously selected event from local storage.
  Future<void> _loadSelectedEvent() async {
    try {
      final prefs = await SharedPreferences.getInstance();
      final eventJson = prefs.getString(_storageKey);
      
      if (eventJson != null) {
        final Map<String, dynamic> data = json.decode(eventJson);
        _selectedEvent = Event.fromJson(data);
        notifyListeners();
      }
    } catch (e) {
      debugPrint('Error loading selected event: $e');
    }
  }

  /// Saves [event] as the active context and persists it.
  Future<void> selectEvent(Event event) async {
    _selectedEvent = event;
    
    try {
      final prefs = await SharedPreferences.getInstance();
      await prefs.setString(_storageKey, json.encode(event.toJson()));
    } catch (e) {
      debugPrint('Error saving selected event: $e');
    }
    
    notifyListeners();
  }

  /// Clears the current event selection both in memory and storage.
  Future<void> clearEvent() async {
    _selectedEvent = null;
    
    try {
      final prefs = await SharedPreferences.getInstance();
      await prefs.remove(_storageKey);
    } catch (e) {
      debugPrint('Error clearing selected event: $e');
    }
    
    notifyListeners();
  }

  /// Indicates whether an event is currently selected.
  bool get hasSelectedEvent => _selectedEvent != null;
}
