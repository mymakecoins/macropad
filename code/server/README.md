# Macro Pad Virtual - Servidor Desktop (.NET 9)

Aplicativo servidor para Windows, Linux e macOS desenvolvido com .NET 9 Worker Service.

## Requisitos

- .NET 9 SDK ou superior
- Permissões de acessibilidade do sistema operacional (para simulação de teclado/mouse)
- Para Linux: `xdotool` instalado (`sudo apt-get install xdotool` ou equivalente)

## Instalação

```bash
# Restaurar dependências
dotnet restore

# Build
dotnet build

# Executar
dotnet run
```

## Execução

### Modo Desenvolvimento

```bash
dotnet run
```

### Build de Produção

```bash
dotnet publish -c Release -r <RID> --self-contained
```

Onde `<RID>` pode ser:
- `win-x64` (Windows 64-bit)
- `linux-x64` (Linux 64-bit)
- `osx-x64` (macOS Intel)
- `osx-arm64` (macOS Apple Silicon)

## Estrutura do Projeto

- `Program.cs` - Ponto de entrada e configuração do Worker Service
- `Models/` - Modelos de dados (Action, Profile, Message, etc.)
- `Services/` - Serviços principais:
  - `DiscoveryService.cs` - Serviço de descoberta UDP (porta 8765)
  - `WebSocketService.cs` - Servidor WebSocket (porta 8766)
  - `MacroEngine.cs` - Motor de execução de macros
  - `SystemTrayService.cs` - Interface de system tray (Windows)

## Permissões Necessárias

O servidor requer permissões de acessibilidade do sistema operacional para simular entradas de teclado e mouse:

- **Windows**: Permissões de acessibilidade (configuradas automaticamente)
- **macOS**: Acessibilidade em Preferências do Sistema > Privacidade e Segurança > Acessibilidade
- **Linux**: Depende da distribuição (geralmente via polkit) e requer `xdotool` instalado

## Funcionalidades

### Descoberta UDP
- Escuta na porta 8765
- Responde a mensagens de descoberta com informações do servidor
- Gera PINs de pareamento

### Servidor WebSocket
- Escuta na porta 8766
- Gerencia clientes conectados
- Processa mensagens (PAIR, EXECUTE, etc.)
- Executa macros através do MacroEngine

### Motor de Macros
- Executa ações de teclado (atalhos, texto)
- Executa comandos do sistema
- Suporta delays
- Cross-platform (Linux, Windows, macOS)

### System Tray (Windows)
- Ícone na bandeja do sistema
- Menu de contexto (Mostrar, Sair)
- Execução em background

## Dependências Externas

### Linux
- `xdotool` - Para simulação de teclado/mouse

### Windows
- Windows Forms (incluído no .NET)

### macOS
- AppleScript (incluído no macOS)

## Desenvolvimento

### Adicionar Nova Ação
1. Adicione o tipo de ação em `Models/ActionType.cs`
2. Implemente a lógica em `Services/MacroEngine.cs`
3. Atualize os modelos de dados se necessário

### Adicionar Novo Serviço
1. Crie a classe do serviço em `Services/`
2. Implemente `IHostedService` ou `BackgroundService`
3. Registre o serviço em `Program.cs`

## Troubleshooting

### Erro ao executar macros no Linux
- Certifique-se de que `xdotool` está instalado
- Verifique as permissões de acessibilidade do sistema

### Erro ao iniciar servidor WebSocket
- Verifique se a porta 8766 está disponível
- Certifique-se de que o usuário tem permissões para abrir portas

### System Tray não aparece
- System Tray é suportado apenas no Windows
- Em Linux e macOS, a aplicação roda em background sem interface gráfica

## Migração do Rust/Tauri

Este projeto foi migrado do servidor Rust/Tauri original. As principais mudanças:

- **Linguagem**: Rust → C#
- **Framework**: Tauri → .NET 9 Worker Service
- **UI**: Tauri Window → System Tray (Windows) ou Background Service
- **Descoberta UDP**: Mantida a mesma funcionalidade
- **WebSocket**: Mantida a mesma funcionalidade
- **Macros**: Implementação cross-platform usando ferramentas do sistema
