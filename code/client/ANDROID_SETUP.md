# Guia de Configuração Android

## Status da Configuração

✅ **Projeto Android configurado**
- Arquivos Android criados
- Permissões de rede configuradas
- Nome do app: "Macro Pad Virtual"

## Emulador Disponível

Você tem um emulador disponível:
- **ID:** `Medium_Phone_API_36.1`
- **Nome:** Medium Phone API 36.1

## Execução Rápida

### Método 1: Script Automatizado (Recomendado)

```bash
cd code/client
./run.sh
```

1. Selecione opção **5** para iniciar o emulador
2. Aguarde o emulador iniciar (30-60 segundos)
3. Execute o script novamente e selecione opção **3** para rodar o app

### Método 2: Linha de Comando

```bash
# 1. Iniciar emulador
cd code/client
flutter emulators --launch Medium_Phone_API_36.1

# 2. Aguardar emulador iniciar (abrir em outro terminal ou aguardar)
# Verificar se está pronto:
flutter devices

# 3. Executar app
flutter run -d android
```

## Permissões Configuradas

O `AndroidManifest.xml` já inclui todas as permissões necessárias:

- ✅ `INTERNET` - Comunicação WebSocket
- ✅ `ACCESS_NETWORK_STATE` - Verificar estado da rede
- ✅ `ACCESS_WIFI_STATE` - Descoberta de servidores
- ✅ `CHANGE_WIFI_MULTICAST_STATE` - Broadcast UDP
- ✅ `usesCleartextTraffic="true"` - Permitir HTTP (não HTTPS) para desenvolvimento local

## Troubleshooting

### Emulador não aparece em `flutter devices`

1. Verifique se o emulador está rodando:
   ```bash
   flutter emulators
   ```

2. Aguarde mais tempo (emuladores podem levar 1-2 minutos para iniciar)

3. Reinicie o ADB:
   ```bash
   adb kill-server
   adb start-server
   flutter devices
   ```

### Erro de licenças Android

Se aparecer erro sobre licenças:
```bash
flutter doctor --android-licenses
# Pressione 'y' para aceitar todas as licenças
```

### Erro de compilação

Se houver erro de compilação, limpe o projeto:
```bash
cd code/client
flutter clean
flutter pub get
flutter run -d android
```

## Notas Importantes

- O emulador precisa estar na mesma rede Wi-Fi que o servidor para descoberta funcionar
- Para desenvolvimento local, o servidor deve estar rodando na mesma máquina ou rede
- O app usa WebSocket (ws://) que requer `usesCleartextTraffic="true"` no Android

