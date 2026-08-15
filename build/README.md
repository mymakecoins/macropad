# Scripts de Build - Macro Pad Virtual

Este diretório contém scripts para gerar os instaladores das aplicações Macro Pad Virtual.

## Instaladores Gerados

- **server.deb** - Pacote Debian para o servidor desktop (.NET 8)
- **client.apk** - Pacote Android para o cliente mobile (Flutter)

## Pré-requisitos

### Para gerar server.deb:
- `.NET 8 SDK` ou superior
- `dpkg-deb` (geralmente instalado via `dpkg-dev`)
- `xdotool` (será verificado durante a instalação)

### Para gerar client.apk:
- `Flutter SDK 3.0+`
- `Android SDK` configurado
- Variáveis de ambiente do Android configuradas (`ANDROID_HOME`, `PATH`)

## Uso

### Gerar todos os instaladores

```bash
cd build
./build-all.sh
```

Os instaladores serão gerados no diretório `build/`:
- `build/server.deb`
- `build/client.apk`

### Gerar apenas o servidor (.deb)

```bash
cd build
./build-server-deb.sh
```

### Gerar apenas o cliente (.apk)

```bash
cd build
./build-client-apk.sh
```

## Instalação dos Pacotes Gerados

### Instalar server.deb

```bash
sudo dpkg -i build/server.deb

# Se houver dependências faltando:
sudo apt-get install -f
```

Após a instalação, o servidor pode ser executado com:
```bash
macropad-server
```

### Instalar client.apk

O APK pode ser instalado em dispositivos Android via:

1. **ADB (recomendado)**:
```bash
adb install build/client.apk
```

2. **Transferência manual**: Copie o arquivo para o dispositivo e instale via gerenciador de arquivos.

## Estrutura do Pacote .deb

O pacote `server.deb` contém:
- `/usr/bin/macropad-server` - Executável principal
- `/usr/lib/macropad-server/` - Binários da aplicação
- `/etc/macropad-server/appsettings.json` - Configuração padrão
- `/usr/share/applications/macropad-server.desktop` - Entrada de aplicativo

## Informações dos Pacotes

### server.deb
- **Versão**: 1.0.0
- **Arquitetura**: amd64
- **Dependências**: libc6, libssl3, xdotool
- **Tamanho aproximado**: ~50-100 MB (dependendo das dependências do .NET)

### client.apk
- **Versão**: 1.0.0+1 (baseado no pubspec.yaml)
- **Package**: com.example.macro_pad_client
- **Tamanho aproximado**: ~20-50 MB

## Troubleshooting

### Erro ao gerar .deb: "dpkg-deb: command not found"
```bash
sudo apt-get install dpkg-dev
```

### Erro ao gerar .apk: "Flutter not found"
Certifique-se de que o Flutter está instalado e no PATH:
```bash
flutter doctor
```

### Erro ao gerar .apk: Android SDK não encontrado
Configure as variáveis de ambiente:
```bash
export ANDROID_HOME=$HOME/Android/Sdk
export PATH=$PATH:$ANDROID_HOME/tools:$ANDROID_HOME/platform-tools
```

### Erro ao instalar .deb: dependências faltando
```bash
sudo apt-get install -f
```

## Notas

- Os scripts assumem que você está executando a partir do diretório `build/`
- O build do servidor cria uma versão self-contained do .NET (inclui todas as dependências)
- O build do cliente gera um APK de release assinado com chave de debug (para produção, configure assinatura adequada)





