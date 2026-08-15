# Objective Spec: Empacotamento Debian .deb & Validação Systemd do Macro Pad V3 (RF-031 / RF-032)
Date: 2026-08-15
Status: APPROVED

## 1. Problem & Desired Outcome
- **Context:** O servidor MacroPad V3 deve ser empacotado como um aplicativo autocontido nativo para Ubuntu 24.04 LTS (x64) com suporte a atalhos XDG Desktop, comando de terminal `/usr/bin/macropad` e serviço systemd de usuário (`macropad.service`) com hardening.
- **Outcome:** Compilar a aplicação em Release linux-x64 self-contained, gerar o pacote Debian `.deb` atualizado via `build/build-v3-deb.sh`, e certificar a integridade do pacote gerado, dos arquivos de controle `DEBIAN/control`, `postinst`, `prerm` e da suíte de testes de empacotamento em `DebPackagingAndSystemdTests.cs`.

## 2. Scope Boundaries
- **In-Scope:**
  - Script de build `build/build-v3-deb.sh`.
  - Arquivo de serviço `build/macropad.service`.
  - Geração e verificação do pacote `.deb` final (`build/macropad-v3-server-ubuntu2404-amd64.deb`).
  - Testes de validação de empacotamento em `MacroPad.IntegrationTests/DebPackagingAndSystemdTests.cs`.
- **Non-Goals:**
  - Publicação em repositórios PPA remotos ou PPA Launchpad.

## 3. Acceptance Criteria
- [ ] **AC 1 (Build do Pacote Debian):** A execução do script `build/build-v3-deb.sh` compila o servidor em modo self-contained (linux-x64) e gera com sucesso o arquivo `build/macropad-v3-server-ubuntu2404-amd64.deb` sem erros.
- [ ] **AC 2 (Estrutura de Arquivos e Permissões):** O pacote `.deb` contém o binário `/usr/lib/macropad/MacroPad.Api`, o launcher `/usr/bin/macropad` com permissão de execução (0755), a entrada XDG `/usr/share/applications/macropad-v3.desktop` e o serviço systemd de usuário `/usr/lib/systemd/user/macropad.service` (0644).
- [ ] **AC 3 (Hardening e Regras do Service Systemd):** O arquivo `macropad.service` implementa opções de hardening do systemd (`NoNewPrivileges=true`, `ProtectSystem=full`, `PrivateTmp=true`).
- [ ] **AC 4 (Validação da Suíte de Testes):** Os testes unitários e de integração em `DebPackagingAndSystemdTests.cs` confirmam a sintaxe do control file, existencia dos arquivos e permissões com Exit Code 0.

## 4. Gauntlet Rubric & Verification Battery
- **Standard Build & Packaging Battery:**
  - Execução limpa do script bash `bash build/build-v3-deb.sh`.
  - Verificação de existência e tamanho do pacote `.deb` gerado.
  - Inspeção dos metadados do pacote via `dpkg-deb -I build/macropad-v3-server-ubuntu2404-amd64.deb` e `dpkg-deb -c`.
- **Static Analysis & Test Battery:**
  - Execução de `dotnet test` em `code/v3/server` sem falhas (100% PASS).
