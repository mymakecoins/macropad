# Macro Pad Virtual - Cliente Mobile

Aplicativo cliente para iOS e Android desenvolvido com Flutter e Material Design 3.

## Requisitos

- Flutter SDK 3.0.0 ou superior
- Dart 3.0.0 ou superior

## Instalação

```bash
flutter pub get
```

## Execução

**⚠️ Importante:** Sempre execute os comandos Flutter a partir do diretório `code/client`!

```bash
# Navegar para o diretório do cliente
cd code/client

# Instalar dependências (primeira vez)
flutter pub get

# Executar no Linux (desktop)
flutter run -d linux

# Executar no Chrome (web)
flutter run -d chrome

# Executar no Android (requer dispositivo/emulador conectado)
# Nota: Use o ID específico do dispositivo (ex: emulator-5554)
android_device=$(flutter devices | grep -E "android|emulator" | head -1 | awk -F '•' '{print $2}' | xargs)
flutter run -d "$android_device"

# Executar no iOS (apenas no macOS)
flutter run -d ios
```

### Usando o script de execução

```bash
cd code/client
./run.sh
```

### Verificar dispositivos disponíveis

```bash
flutter devices
```

### Executar no Android

#### Pré-requisitos

1. **Android Studio instalado** com Android SDK
2. **Emulador Android configurado** ou dispositivo físico conectado via USB

#### Passos para executar

**Opção 1: Usando o script (recomendado)**
```bash
cd code/client
./run.sh
# Selecione a opção 5 para iniciar um emulador
# Depois selecione a opção 3 para executar o app
```

**Opção 2: Manual**

1. **Listar emuladores disponíveis:**
```bash
flutter emulators
```

2. **Iniciar um emulador:**
```bash
flutter emulators --launch <emulator_id>
# Exemplo: flutter emulators --launch Medium_Phone_API_36.1
```

3. **Aguardar o emulador iniciar** (pode levar 1-2 minutos)

4. **Verificar dispositivos disponíveis:**
```bash
flutter devices
```

5. **Executar o aplicativo:**
```bash
# Pegar o ID do dispositivo Android
android_device=$(flutter devices | grep -E "android|emulator" | head -1 | awk -F '•' '{print $2}' | xargs)
flutter run -d "$android_device"
# Ou usar o ID diretamente (exemplo: emulator-5554)
flutter run -d emulator-5554
```

#### Criar um novo emulador (se necessário)

1. Abra o Android Studio
2. Vá em **Tools > Device Manager**
3. Clique em **Create Device**
4. Escolha um dispositivo (ex: Pixel 5)
5. Escolha uma imagem do sistema (recomendado: API 33 ou superior)
6. Finalize a criação

Ou via linha de comando:
```bash
flutter emulators --create --name meu_emulador
```

#### Permissões configuradas

O aplicativo já está configurado com as seguintes permissões no Android:
- `INTERNET` - Para comunicação WebSocket
- `ACCESS_NETWORK_STATE` - Para verificar estado da rede
- `ACCESS_WIFI_STATE` - Para descoberta de servidores na rede local
- `CHANGE_WIFI_MULTICAST_STATE` - Para broadcast UDP

## Estrutura do Projeto

- `lib/main.dart` - Ponto de entrada da aplicação
- `lib/models/` - Modelos de dados
- `lib/services/` - Serviços (WebSocket, descoberta, etc.)
- `lib/screens/` - Telas da aplicação
- `lib/widgets/` - Componentes reutilizáveis
- `lib/providers/` - Gerenciamento de estado (Provider)

