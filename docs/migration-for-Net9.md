# Plano de migração do servidor Rust/Tauri para .NET 9:
## Etapas:
### Estrutura do projeto .NET 9
- Modelos de dados (C#)
- Serviço de descoberta UDP
- Servidor WebSocket
- Motor de execução de macros
- Interface de sistema tray
- Configuração e build
- Criando a estrutura inicial do projeto .NET 9:

### Plano de migração para .NET 9:

#### Etapa 1: Criar a estrutura do projeto .NET 9
1 - Criar projeto de aplicativo console/worker
2 - Configurar para .NET 9
3 - Adicionar pacotes NuGet necessários

#### Etapa 2: Migrar modelos de dados
1 - Converter structs Rust para classes C#
2 - Implementar serialização JSON

#### Etapa 3: Implementar serviço de descoberta UDP
1 - Servidor UDP na porta 8765
2 - Broadcast de resposta de descoberta

#### Etapa 4: Implementar servidor WebSocket
1 - Servidor WebSocket na porta 8766
2 - Gerenciamento de clientes conectados
3 - Processamento de mensagens

#### Etapa 5: Implementar motor de execução de macros
1 - Simulação de teclado/mouse (biblioteca cross-platform)
2 - Execução de ações (atalhos, texto, comandos, delays)

#### Etapa 6: Implementar system tray
1 - Ícone na bandeja do sistema
2 - Menu de contexto
3 - Execução em background

#### Etapa 7: Configuração e build
1 - Arquivos de configuração
2 - Scripts de build
3 - Documentação atualizada