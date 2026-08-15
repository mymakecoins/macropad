# Macro Pad v3 Server

Esta solução contém o slice server-centric do Macro Pad v3. O código legado em
`code/server` não participa desta solução.

Execute os comandos a partir deste diretório:

```bash
dotnet restore MacroPad.sln
dotnet build MacroPad.sln
dotnet test MacroPad.sln
```

Os projetos de produção estão em `src/`; os testes de unidade, integração e
arquitetura estão em `tests/`.

## Operação local

Checklist operacional:

```bash
cd code/v3/server
dotnet restore
dotnet ef database update --project src/MacroPad.Infrastructure --startup-project src/MacroPad.Api
dotnet run --project src/MacroPad.Api --environment Development
dotnet test MacroPad.sln
```

No ambiente `Development` (e nos testes), o seed cria um dispositivo e o token
bruto aparece somente na configuração local/saída de inicialização; o banco
persiste apenas o hash. O endpoint `GET /health` é público. As demais rotas
exigem `Authorization: Bearer <token>`.

O slice implementado expõe `GET/POST/PUT/DELETE /api/configurations` e
`POST /api/executions`; o pedido de execução aceita somente `macroId` e
`requestId`, e a execução usa o snapshot persistido no servidor. A resposta
retorna `Accepted` ou `OK` para uma requisição idempotente repetida.

## Limitações do slice

Este fechamento não inclui QR Code, pareamento, pinning, Flutter, Avalonia,
WebSocket, descoberta, pacote `.deb`, executor Wayland/X11, comandos do
sistema ou scripts. Também não inclui endpoints REST separados para
`Profile`, `Page`, `Button` e `Macro`, nem um endpoint HTTP de consulta do
status terminal ou do fake sink; a configuração aninhada é persistida pela
API de configurações e o estado terminal é verificado pela infraestrutura de
execução nos testes.

## Evidências executadas

Resultados observados:

- `dotnet test tests/MacroPad.IntegrationTests --filter FullyQualifiedName~VerticalSliceTests -v normal`: PASS, 1 teste, 0 falhas, 0 warnings.
- `dotnet restore code/v3/server/MacroPad.sln`: PASS; 8 projetos restaurados/atualizados.
- `dotnet build code/v3/server/MacroPad.sln --configuration Release --no-restore`: a primeira execução falhou por `Permission denied` no named pipe do compiler server, sem warnings/erros de código; a reprodução single-node `dotnet build code/v3/server/MacroPad.sln --configuration Release --no-restore -m:1` passou, 0 warnings, 0 erros.
- `dotnet test code/v3/server/MacroPad.sln --configuration Release --no-build`: PASS, 63 testes, 0 falhas, 0 ignorados.
- `git diff --check -- code/v3/server/README.md code/v3/server/tests/MacroPad.IntegrationTests/VerticalSliceTests.cs`: PASS.

A inspeção `rg` foi executada sobre `code/v3/server`. Ela confirmou que não há
referências a `xdotool`, `uinput` ou `WebSocket` no código, mas encontrou
`SystemCommand` no domínio/testes, `Process.Start` no host de testes e menções
textuais a QR Code e `code/server` nesta documentação. Esses itens são
limitações/artefatos existentes do slice atual e não foram alterados nesta
Task. O schema persiste `TokenHash`, não o token bruto; logs registram apenas
o identificador do dispositivo e um prefixo de hash em falha de autenticação,
sem payloads ou textos de macro.

Nenhum arquivo sob `docs/` foi adicionado ao Git.
