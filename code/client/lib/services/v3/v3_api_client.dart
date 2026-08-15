import 'dart:convert';
import 'package:http/http.dart' as http;
import '../../models/v3/v3_models.dart';

class V3ApiClient {
  final String baseUrl;
  final String? bearerToken;
  final http.Client _client;

  V3ApiClient({
    required this.baseUrl,
    this.bearerToken,
    http.Client? client,
  }) : _client = client ?? http.Client();

  Map<String, String> get _headers => {
        'Content-Type': 'application/json',
        if (bearerToken != null && bearerToken!.isNotEmpty)
          'Authorization': 'Bearer $bearerToken',
      };

  Future<V3ClaimResult> claimDevice({
    required String sessionId,
    required String pin,
    required String rawSecret,
    required String deviceName,
    required String installationId,
  }) async {
    final uri = Uri.parse('$baseUrl/api/v1/pairing/claim');
    final response = await _client.post(
      uri,
      headers: _headers,
      body: jsonEncode({
        'sessionId': sessionId,
        'pin': pin,
        'rawSecret': rawSecret,
        'deviceName': deviceName,
        'installationId': installationId,
      }),
    );

    if (response.statusCode == 200) {
      final json = jsonDecode(response.body) as Map<String, dynamic>;
      return V3ClaimResult.fromJson(json);
    }

    throw Exception('Claim failed with status ${response.statusCode}: ${response.body}');
  }

  Future<List<V3Configuration>> listConfigurations() async {
    final uri = Uri.parse('$baseUrl/api/v1/configurations');
    final response = await _client.get(uri, headers: _headers);

    if (response.statusCode == 200) {
      final list = jsonDecode(response.body) as List<dynamic>;
      return list.map((e) => V3Configuration.fromJson(e as Map<String, dynamic>)).toList();
    }

    if (response.statusCode == 401) {
      throw Exception('UNAUTHORIZED_REVOKED');
    }

    throw Exception('Failed to load configurations: ${response.statusCode}');
  }

  Future<V3Configuration?> getConfiguration(String id) async {
    final uri = Uri.parse('$baseUrl/api/v1/configurations/$id');
    final response = await _client.get(uri, headers: _headers);

    if (response.statusCode == 200) {
      final json = jsonDecode(response.body) as Map<String, dynamic>;
      return V3Configuration.fromJson(json);
    }

    if (response.statusCode == 404) {
      return null;
    }

    if (response.statusCode == 401) {
      throw Exception('UNAUTHORIZED_REVOKED');
    }

    throw Exception('Failed to load configuration $id: ${response.statusCode}');
  }
}
