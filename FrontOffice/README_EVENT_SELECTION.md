# Seleção de Evento - FrontOffice

## Funcionalidade Implementada

Esta implementação permite que clientes escolham um evento e vejam apenas os stands desse evento, conforme especificado no issue.

## Critérios Gherkin Atendidos

### ✅ Cenário 1: Seleção de evento
```gherkin
Dado eventos ativos
Quando seleciono um evento
Então apenas vejo stands/feeds/pedidos desse evento
```

### ✅ Cenário 2: Mudança de evento
```gherkin
Dado que mudo de evento
Quando confirmo a mudança
Então o carrinho atual é limpo e a navegação passa ao novo contexto
```

## Arquitetura

### Modelos (`lib/models/`)
- **`event.dart`**: Modelo de evento com campos da API e cálculo de distância (Haversine)
- **`stand.dart`**: Modelo de stand com informações do evento associado

### Providers (`lib/providers/`)
- **`event_context.dart`**: Gerencia o evento selecionado com persistência via SharedPreferences
- **`cart.dart`**: Gerencia o carrinho de compras com limpeza automática ao trocar eventos

### Serviços (`lib/services/`)
- **`api_client.dart`**: Cliente HTTP para comunicação com a API
  - `getEvents()`: Busca todos os eventos
  - `getStands()`: Busca todos os stands
  - `getStandsByEvent()`: Filtra stands por nome do evento (client-side)

### Páginas (`lib/pages/`)
- **`event_selection_page.dart`**: 
  - Lista eventos ativos
  - Botão "Perto de mim" com geolocalização
  - Ordena eventos por distância
  - Confirma mudança de evento se carrinho tiver itens
  
- **`stands_page.dart`**:
  - Exibe stands do evento selecionado
  - Mostra nome do evento no AppBar
  - Badge do carrinho com contador
  - Permite trocar de evento

## Fluxo de Navegação

1. **Primeira execução**: App inicia em `EventSelectionPage`
2. **Usuário seleciona evento**: Evento é persistido e navega para `StandsPage`
3. **Próximas execuções**: App carrega evento salvo e vai direto para `StandsPage`
4. **Trocar evento**: Confirma limpeza do carrinho e volta para `EventSelectionPage`

## Funcionalidades de Localização

### "Perto de Mim"
- Solicita permissão de localização ao usuário
- Obtém coordenadas GPS do dispositivo
- Calcula distância até cada evento usando fórmula Haversine
- Ordena eventos por proximidade
- Exibe distância em metros ou quilômetros

### Permissões Necessárias

#### Android (`android/app/src/main/AndroidManifest.xml`)
```xml
<uses-permission android:name="android.permission.ACCESS_FINE_LOCATION" />
<uses-permission android:name="android.permission.ACCESS_COARSE_LOCATION" />
```

#### iOS (`ios/Runner/Info.plist`)
```xml
<key>NSLocationWhenInUseUsageDescription</key>
<string>Este app precisa de sua localização para mostrar eventos próximos</string>
```

#### Web
Permissão solicitada automaticamente pelo navegador.

## Dependências Adicionadas

```yaml
dependencies:
  http: ^1.1.0              # Cliente HTTP
  geolocator: ^10.1.0       # Geolocalização
  shared_preferences: ^2.2.2 # Persistência local
  provider: ^6.1.1          # Gerenciamento de estado
```

## Instalação

```bash
cd FrontOffice
flutter pub get
```

## Configuração da API

Edite `lib/services/api_client.dart` para configurar a URL base:

```dart
static const String baseUrl = 'http://localhost:5000/api';
```

Para web, use o IP da máquina ou configure CORS no backend.

## Executar

```bash
flutter run -d chrome  # Para web
flutter run -d <device_id>  # Para mobile
```

## Limitações Conhecidas

### Backend
- **`GET /api/stands`** não aceita filtro por `eventId`
- Filtragem é feita no cliente comparando `stand.eventName` com `event.name`
- Comentário TODO adicionado no controller para futura melhoria

### Implementação Atual
- Páginas de detalhes do stand, menu e carrinho marcadas com TODO
- Feed de posts ainda não implementado
- Pedidos ainda não implementados

## Próximos Passos

1. **Backend**: Adicionar parâmetro `eventId` em `/api/stands`
2. **FrontOffice**: 
   - Implementar página de detalhes/menu do stand
   - Implementar página do carrinho
   - Implementar feed de posts do evento
   - Implementar histórico de pedidos filtrado por evento

## Estrutura de Arquivos Criados

```
FrontOffice/lib/
├── models/
│   ├── event.dart
│   └── stand.dart
├── providers/
│   ├── event_context.dart
│   └── cart.dart
├── services/
│   └── api_client.dart
└── pages/
    ├── event_selection_page.dart
    └── stands_page.dart
```
