# Macro Pad Virtual

Sistema completo de Macro Pad Virtual composto por um aplicativo cliente (mobile) e um aplicativo servidor (desktop).

## Estrutura do Projeto

```
macro-pad/
├── code/
│   ├── client/          # Aplicativo Flutter (iOS/Android)
│   └── server/          # Aplicativo .NET Worker Service (Windows/macOS/Linux)
└── docs/                # Documentação do projeto
```

## Requisitos

### Cliente (Mobile)
- Flutter SDK 3.0.0 ou superior
- Dart 3.0.0 ou superior
- iOS 13.0+ ou Android 8.0+

### Servidor (Desktop)
- .NET 8 SDK ou superior
- Windows 10+, macOS 10.14+, ou Linux (Ubuntu 20.04+)
- Para Linux: `xdotool` instalado (`sudo apt-get install xdotool` ou equivalente)

## Instalação e Execução

### Cliente

```bash
cd code/client
flutter pub get
flutter run
```

### Servidor

```bash
cd code/server
dotnet restore
dotnet build
dotnet run
```

## Funcionalidades Implementadas

### MVP (Versão 1.0)

✅ **Cliente Mobile:**
- Descoberta automática de servidores via UDP
- Conexão manual via IP/porta
- Interface principal com grid de botões (Material Design 3)
- Indicador de status de conexão
- Suporte a tema claro e escuro
- Estrutura de perfis e páginas

✅ **Servidor Desktop:**
- Servidor WebSocket para comunicação
- Descoberta via broadcast UDP
- Motor de execução de macros
- System tray para execução em background
- Suporte a múltiplos tipos de ação:
  - Atalhos de teclado
  - Inserção de texto
  - Comandos do sistema
  - Delays/pausas

## Próximos Passos

- [ ] Interface de edição de macros no cliente
- [ ] Gerenciamento completo de perfis e páginas
- [ ] Sistema de pareamento via PIN
- [ ] Biblioteca de ícones
- [ ] Persistência de configurações no servidor

## Documentação

Consulte os arquivos em `docs/` para mais detalhes sobre:
- Requisitos funcionais e não-funcionais
- Modelagem do produto
- Exemplos de interface

## Licença

MIT

