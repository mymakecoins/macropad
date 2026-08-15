# Objective Spec: Telemetria e Diagnóstico de Saúde no Endpoint /health (RF-022 / RF-033)
Date: 2026-08-15
Status: APPROVED

## 1. Problem & Desired Outcome
- **Context:** O endpoint `/health` atual retorna apenas `{ status = "ok" }`. Para monitoramento operacional, diagnósticos de suporte e inspeção do estado do servidor MacroPad V3 no Ubuntu/Linux, é necessário expor telemetria estruturada detalhada.
- **Outcome:** Expandir o endpoint `/health` com métricas em tempo real sobre sessão gráfica (X11/Wayland/Headless), profundidade da fila de execução serial, capacidade de conexão ao banco SQLite, contagem de dispositivos cadastrados, opções ativas de retenção de dados e uptime do processo, sem expor tokens ou dados sensíveis.

## 2. Scope Boundaries
- **In-Scope:**
  - `ServerTelemetryHandler` em `MacroPad.Application/Telemetry` (ou `MacroPad.Api/Services`).
  - Atualização de `HealthEndpoints.cs` para injetar telemetria e retornar payload rico.
  - Testes de integração em `MacroPad.IntegrationTests/HealthTelemetryTests.cs` e `MacroPad.IntegrationTests/HealthTelemetryGauntletTests.cs`.
- **Non-Goals:**
  - Exposição de chaves secretas ou hashes de tokens de dispositivos.

## 3. Acceptance Criteria
- [ ] **AC 1 (Estrutura do Payload Telemitrado):** O endpoint `/health` (acesso público anônimo) retorna HTTP 200 OK contendo os campos: `status`, `service`, `version`, `timestamp`, `uptimeSeconds`, `session`, `queue`, `database` e `dataRetention`.
- [ ] **AC 2 (Métricas da Sessão Gráfica Linux):** O campo `session` informa corretamente o tipo de sessão detectada (`X11`, `Wayland` ou `Headless`) e o estado da conexão X11/Wayland.
- [ ] **AC 3 (Métricas da Fila de Execução):** O campo `queue` reflete a profundidade atual da fila `BoundedSerialExecutionQueue` (`currentDepth` e `isFull`).
- [ ] **AC 4 (Métricas do Banco SQLite):** O campo `database` informa se a conexão está ativa (`canConnect = true`) e o número de dispositivos registrados (`registeredDevicesCount`).
- [ ] **AC 5 (Redação de Dados Sensíveis - RF-022):** Nenhum segredo, PIN ou hash de token é vazado no payload de diagnóstico.

## 4. Gauntlet Rubric & Verification Battery
- **Standard Unit & Integration Battery:**
  - Execução de `dotnet test` em `code/v3/server` com 100% dos testes aprovados.
  - Testes validando a resposta JSON de `/health` e sanitização de dados sensíveis.
- **Adversarial & Edge-Case Battery:**
  - **Database Outage Simulation:** Quando o banco SQLite estiver indisponível ou bloqueado, `/health` responde `status = "unhealthy"` com HTTP 503 em vez de estourar exceção não tratada.
  - **High Load Queue Inspection:** Leitura de métricas sob concorrência simultânea da fila serial não trava nem corrompe o estado.
