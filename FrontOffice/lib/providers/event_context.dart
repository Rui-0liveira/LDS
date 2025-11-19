import 'dart:convert';
import 'package:flutter/foundation.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:frontoffice/models/event.dart';

class EventContext extends ChangeNotifier {
  Event? _selectedEvent;
  static const String _storageKey = 'selected_event';

  Event? get selectedEvent => _selectedEvent;

  EventContext() {
    _loadSelectedEvent();
  }

  /// Load previously selected event from persistent storage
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

  /// Select a new event and persist the selection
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

  /// Clear event selection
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

  bool get hasSelectedEvent => _selectedEvent != null;
}
