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
- Avalonia UI framework (incluído no projeto)

## Instalação e Execução

### Cliente

```bash
cd code/client
flutter pub get
flutter run
```

**Primeira execução:**
- O aplicativo exibirá a tela de boas-vindas
- Selecione o modo de conexão desejado:
  - **QR Code** (recomendado): Escaneie o QR Code exibido no servidor
  - **Descoberta Automática**: Busca servidores na rede local
  - **Conexão Direta**: Informe IP e porta manualmente
  - **USB Serial**: Conecte via cabo USB (em desenvolvimento)

### Servidor

```bash
cd code/server
dotnet restore
dotnet build
dotnet run
```

**Primeira execução:**
- O servidor iniciará em background e abrirá a janela principal
- A janela principal exibe o status do servidor e número de clientes conectados
- Use o menu para:
  - **Exibir QR Code**: Mostra QR Code para pareamento rápido
  - **Informações de Rede**: Visualiza IPs e interfaces de rede
  - **Configurações**: Ajusta configurações do servidor
- O ícone na system tray (Windows) permite acesso rápido às funcionalidades

## Funcionalidades Implementadas

### Versão 2.0 - Interface Gráfica e Melhorias de UX

✅ **Cliente Mobile (Flutter):**

**Telas e Navegação:**
- **WelcomeScreen** - Tela de boas-vindas com informações do aplicativo
- **ConnectionModeScreen** - Seleção de modo de conexão (QR Code, Descoberta, Direto, USB)
- **SettingsScreen** - Configurações completas do aplicativo
- **ProfilesScreen** - Gerenciamento de perfis e páginas
- **ButtonConfigScreen** - Configuração detalhada de botões individuais

**Modos de Conexão:**
- ✅ Pareamento via QR Code com validação de PIN e expiração
- ✅ Descoberta automática via UDP broadcast
- ✅ Conexão direta por IP/porta com validação
- ⏳ Conexão USB Serial (em desenvolvimento)

**Configurações e Personalização:**
- ✅ Sistema de configurações persistente (SettingsService)
- ✅ Seleção de tema (Claro/Escuro/Sistema)
- ✅ Configuração de espaçamento do grid
- ✅ Feedback háptico configurável
- ✅ Feedback sonoro configurável
- ✅ Animação de pressionamento configurável
- ✅ Reconexão automática configurável

**Componentes e Serviços:**
- ✅ HapticService - Feedback háptico para interações
- ✅ SettingsService - Gerenciamento centralizado de configurações
- ✅ CustomCard - Componente de card reutilizável
- ✅ MobileFrame - Frame visual para telas mobile

✅ **Servidor Desktop (.NET):**

**Interface Gráfica (Avalonia UI):**
- ✅ **MainWindow** - Janela principal com status do servidor e navegação
- ✅ **QRCodeWindow** - Exibição de QR Code para pareamento com timer de expiração
- ✅ **NetworkInfoWindow** - Informações detalhadas de rede e conexões
- ✅ **SettingsWindow** - Configurações do servidor
- ✅ **WindowManagerService** - Gerenciamento centralizado de janelas

**Funcionalidades:**
- ✅ Integração Worker Service + UI desktop (Avalonia)
- ✅ Exibição de status em tempo real (clientes conectados, status do servidor)
- ✅ Geração e exibição de QR Code para pareamento
- ✅ Informações de rede detalhadas (IPs, interfaces, portas)
- ✅ System tray integrado com acesso às janelas
- ✅ Suporte cross-platform (Windows, Linux, macOS)

**Serviços e Comunicação:**
- ✅ Servidor WebSocket para comunicação
- ✅ Descoberta via broadcast UDP
- ✅ Motor de execução de macros
- ✅ Sistema de pareamento via PIN com QR Code
- ✅ Suporte a múltiplos tipos de ação:
  - Atalhos de teclado
  - Inserção de texto
  - Comandos do sistema
  - Delays/pausas

### Versão 1.0 - MVP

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

## Próximos Passos

- [ ] Finalização da conexão USB Serial
- [ ] Biblioteca de ícones para botões
- [ ] Editor visual de macros avançado
- [ ] Histórico de conexões
- [ ] Sincronização de perfis entre dispositivos
- [ ] Notificações push para eventos do servidor

## Tecnologias Utilizadas

### Cliente (Flutter)
- **Flutter** - Framework multiplataforma
- **Provider** - Gerenciamento de estado
- **mobile_scanner** - Leitura de QR Codes
- **shared_preferences** - Persistência de configurações
- **package_info_plus** - Informações do aplicativo

### Servidor (.NET)
- **.NET 8** - Runtime e SDK
- **Avalonia UI** - Framework de UI cross-platform
- **Worker Service** - Execução em background
- **WebSocket** - Comunicação em tempo real
- **System.IO.Ports** - Comunicação serial (USB)

## Arquitetura

O sistema é composto por duas aplicações principais:

1. **Cliente (Mobile)**: Aplicativo Flutter que funciona como controle remoto, permitindo executar macros configuradas no servidor através de um grid de botões personalizável.

2. **Servidor (Desktop)**: Aplicativo .NET Worker Service com interface gráfica Avalonia que executa as macros recebidas do cliente e gerencia conexões, perfis e configurações.

A comunicação entre cliente e servidor pode ser estabelecida através de:
- **WebSocket** (via rede local ou conexão direta)
- **QR Code** (pareamento rápido com PIN temporário)
- **USB Serial** (em desenvolvimento)

## Documentação

Consulte os arquivos em `docs/` para mais detalhes sobre:
- Requisitos funcionais e não-funcionais
- Modelagem do produto
- Exemplos de interface
- Planos de implementação (QR Code, USB, IP Connect)
- Mapa de telas e interfaces

## Licença

MIT

