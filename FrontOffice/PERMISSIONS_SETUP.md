# Configuração de Permissões - FrontOffice Mobile

## Android

### 1. Adicionar permissões ao AndroidManifest.xml

Arquivo: `android/app/src/main/AndroidManifest.xml`

Adicione dentro da tag `<manifest>` (antes de `<application>`):

```xml
<uses-permission android:name="android.permission.ACCESS_FINE_LOCATION" />
<uses-permission android:name="android.permission.ACCESS_COARSE_LOCATION" />
<uses-permission android:name="android.permission.INTERNET" />
```

### 2. Configurar Network Security (para conexões HTTP em desenvolvimento)

Se usar HTTP (não HTTPS) em desenvolvimento, crie o arquivo:

`android/app/src/main/res/xml/network_security_config.xml`

```xml
<?xml version="1.0" encoding="utf-8"?>
<network-security-config>
    <base-config cleartextTrafficPermitted="true">
        <trust-anchors>
            <certificates src="system" />
        </trust-anchors>
    </base-config>
</network-security-config>
```

E adicione no `AndroidManifest.xml` dentro da tag `<application>`:

```xml
<application
    android:networkSecurityConfig="@xml/network_security_config"
    ...>
```

## iOS

### 1. Adicionar descrições de permissão ao Info.plist

Arquivo: `ios/Runner/Info.plist`

Adicione dentro da tag `<dict>`:

```xml
<key>NSLocationWhenInUseUsageDescription</key>
<string>Este app precisa de sua localização para mostrar eventos próximos</string>
<key>NSLocationAlwaysUsageDescription</key>
<string>Este app precisa de sua localização para mostrar eventos próximos</string>
```

### 2. Configurar ATS (App Transport Security) para HTTP

Se usar HTTP em desenvolvimento, adicione no `Info.plist`:

```xml
<key>NSAppTransportSecurity</key>
<dict>
    <key>NSAllowsArbitraryLoads</key>
    <true/>
</dict>
```

**⚠️ ATENÇÃO**: Remova isso em produção e use HTTPS!

## Web

Não requer configuração adicional. O navegador solicitará permissão automaticamente.

### Importante para desenvolvimento web:

- Use **HTTPS** ou **localhost** para acessar a API
- Se API estiver em outra máquina, configure **CORS** no backend
- Navegadores modernos podem bloquear geolocalização em HTTP (exceto localhost)

## Exemplo de configuração CORS no backend (.NET)

Arquivo: `API/Program.cs`

```csharp
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontOffice", policy =>
    {
        policy.WithOrigins("http://localhost:*")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

// Depois de app.Build()
app.UseCors("AllowFrontOffice");
```

## Testando Permissões

### Android/iOS
1. Instale o app no dispositivo/emulador
2. Ao clicar em "Perto de mim", o sistema solicitará permissão
3. Conceda a permissão
4. Eventos serão ordenados por distância

### Web
1. Acesse via navegador
2. Clique em "Perto de mim"
3. Navegador mostrará popup de permissão
4. Clique em "Permitir"

## Troubleshooting

### Permissão negada permanentemente (Android)
- Vá em Configurações > Apps > FrontOffice > Permissões
- Ative "Localização"

### Permissão negada permanentemente (iOS)
- Vá em Ajustes > FrontOffice > Localização
- Selecione "Ao Usar o App"

### Geolocalização não funciona na web
- Verifique se está usando HTTPS ou localhost
- Abra o console do navegador para ver erros
- Alguns navegadores bloqueiam em janelas anônimas

### API não acessível do mobile
- Verifique se o dispositivo está na mesma rede
- Use o IP da máquina ao invés de localhost
- Configure CORS no backend
- Desative firewall temporariamente para testar
