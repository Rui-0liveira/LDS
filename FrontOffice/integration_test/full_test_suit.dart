import 'package:flutter_test/flutter_test.dart';
import 'package:integration_test/integration_test.dart';

import 'create_order_e2e_test.dart' as compra;
import 'view_feed_e2e_test.dart' as feed;
import 'view_orders_e2e_test.dart' as historico;

void main() {
  IntegrationTestWidgetsFlutterBinding.ensureInitialized();

  group('Suite Completa de Testes E2E (Mobile)', () {
    compra.main();

    feed.main();

    historico.main();
  });
}