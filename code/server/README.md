# Macro Pad Virtual - Servidor Desktop

Aplicativo servidor para Windows, macOS e Linux desenvolvido com Tauri e Rust.

## Requisitos

- Rust 1.70 ou superior
- Node.js 18 ou superior
- Dependências do sistema para Tauri (ver [documentação oficial](https://tauri.app/v1/guides/getting-started/prerequisites))

## Instalação

```bash
# Instalar dependências Rust
cargo build

# Instalar dependências Node.js
npm install
```

## Execução

```bash
# Modo desenvolvimento
npm run dev

# Build de produção
npm run build
```

## Estrutura do Projeto

- `src/main.rs` - Ponto de entrada e configuração do Tauri
- `src/discovery.rs` - Serviço de descoberta UDP
- `src/websocket.rs` - Servidor WebSocket
- `src/macro_engine.rs` - Motor de execução de macros
- `src/models.rs` - Modelos de dados

## Permissões Necessárias

O servidor requer permissões de acessibilidade do sistema operacional para simular entradas de teclado e mouse:

- **Windows**: Permissões de acessibilidade
- **macOS**: Acessibilidade em Preferências do Sistema
- **Linux**: Depende da distribuição (geralmente via polkit)

