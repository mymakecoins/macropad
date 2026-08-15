# Configuração do Tauri para Desenvolvimento

Este documento lista as dependências e configurações necessárias para executar o servidor usando `pnpm dev`.

## ✅ Configurações Realizadas

1. **Node.js e pnpm**: ✅ Configurados
   - Dependências instaladas com `pnpm install`
   - Tauri CLI instalado localmente

2. **Rust e Cargo**: ✅ Instalados
   - Rust 1.91.1 instalado via rustup
   - Cargo 1.91.1 disponível
   - PATH configurado no `~/.bashrc`

3. **Java JDK 17**: ✅ Configurado
   - JAVA_HOME configurado no `~/.bashrc`

4. **Dependências do Sistema (Parcialmente Instaladas)**:
   - ✅ `libx11-dev` - Instalado
   - ✅ `libxcb1-dev` - Instalado
   - ✅ `libxkbcommon-dev` - Instalado
   - ✅ `libssl-dev` - Instalado
   - ✅ `pkg-config` - Instalado
   - ✅ `xdotool` - Instalado (para simulação de teclado/mouse)

## ⚠️ Dependências Faltando

As seguintes dependências precisam ser instaladas para compilar o Tauri:

```bash
sudo apt-get install -y \
  libgtk-3-dev \
  libwebkit2gtk-4.0-dev \
  libwebkit2gtk-4.1-dev \
  libayatana-appindicator3-dev \
  librsvg2-dev \
  libsoup2.4-dev \
  libjavascriptcoregtk-4.0-dev \
  libjavascriptcoregtk-4.1-dev \
  libgdk-pixbuf-2.0-dev
```

## 📋 Comando Completo de Instalação

Execute o seguinte comando para instalar todas as dependências necessárias:

```bash
sudo apt-get update && sudo apt-get install -y \
  libgtk-3-dev \
  libwebkit2gtk-4.0-dev \
  libwebkit2gtk-4.1-dev \
  libayatana-appindicator3-dev \
  librsvg2-dev \
  libsoup2.4-dev \
  libjavascriptcoregtk-4.0-dev \
  libjavascriptcoregtk-4.1-dev \
  libgdk-pixbuf-2.0-dev \
  libx11-dev \
  libxcb1-dev \
  libxkbcommon-dev \
  libssl-dev \
  pkg-config \
  xdotool \
  build-essential
```

## 🚀 Como Executar

Após instalar todas as dependências:

```bash
cd /home/mymakecoins/_code/macro-pad/code/server
source "$HOME/.cargo/env"  # Se necessário em novo terminal
pnpm dev
```

## 🔍 Validação

Para validar se tudo está configurado:

1. **Verificar Rust/Cargo**:
   ```bash
   cargo --version
   rustc --version
   ```

2. **Verificar Node.js/pnpm**:
   ```bash
   node --version
   pnpm --version
   ```

3. **Verificar dependências do sistema**:
   ```bash
   pkg-config --modversion gtk+-3.0
   pkg-config --modversion webkit2gtk-4.0
   pkg-config --modversion webkit2gtk-4.1
   pkg-config --modversion libsoup-2.4
   pkg-config --modversion javascriptcoregtk-4.0
   pkg-config --modversion javascriptcoregtk-4.1
   ```

## 📝 Notas

- O primeiro build do Tauri pode levar vários minutos enquanto compila todas as dependências Rust
- Certifique-se de ter pelo menos 2GB de espaço em disco disponível para a compilação
- Se encontrar erros de compilação relacionados ao X11, verifique se todas as dependências de desenvolvimento estão instaladas

