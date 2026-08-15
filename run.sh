#!/usr/bin/env bash

# ==============================================================================
# Macro Pad Virtual - Script de Gerenciamento (run.sh)
# ==============================================================================

set -e

# Diretórios e arquivos
ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
CLIENT_DIR="$ROOT_DIR/code/client"
SERVER_DIR="$ROOT_DIR/code/server"
PID_FILE="$SERVER_DIR/.server.pid"
LOG_FILE="$SERVER_DIR/server.log"

# Cores para output no terminal
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m' # Sem Cor

# Função de ajuda / uso
show_help() {
    echo -e "${BLUE}=== Macro Pad Virtual - Gerenciador ===${NC}"
    echo ""
    echo "Uso: ./run.sh [OPÇÃO]"
    echo ""
    echo "Opções:"
    echo "  --apk        Compila e gera o arquivo APK do client para teste em dispositivo móvel (trata dependências do Flutter, Android SDK e Java 17+)"
    echo "  --start      Inicia o servidor desktop e abre a interface de configuração da ferramenta"
    echo "  --stop       Derruba/encerra o servidor desktop em execução"
    echo "  --status     Exibe o status atual do servidor desktop"
    echo "  --help, -h   Exibe esta mensagem de ajuda"
    echo ""
    echo "Exemplos:"
    echo "  ./run.sh --start"
    echo "  ./run.sh --stop"
    echo "  ./run.sh --apk"
    echo ""
}

# Configurar/Verificar Java (Garantir JDK 17+ para compilação do Gradle)
setup_java_env() {
    JDK_CANDIDATES=(
        "$HOME/.java-sdk/jdk-17.0.12+7"
        "$HOME/.java-sdk/java-17"
        "/usr/lib/jvm/java-17-openjdk-amd64"
        "/usr/lib/jvm/java-17-openjdk"
        "/usr/lib/jvm/java-21-openjdk-amd64"
        "/usr/lib/jvm/java-11-openjdk-amd64"
    )

    FOUND_JDK=""
    for jdk_dir in "${JDK_CANDIDATES[@]}"; do
        if [ -x "$jdk_dir/bin/java" ]; then
            FOUND_JDK="$jdk_dir"
            break
        fi
    done

    # Buscar dinamicamente qualquer versão JDK 11+ em ~/.java-sdk se existir
    if [ -z "$FOUND_JDK" ] && [ -d "$HOME/.java-sdk" ]; then
        DYNAMIC_JDK=$(find "$HOME/.java-sdk" -maxdepth 2 -name "java" -type f -path "*/bin/java" 2>/dev/null | head -n 1 | sed 's|/bin/java||')
        if [ -n "$DYNAMIC_JDK" ]; then
            FOUND_JDK="$DYNAMIC_JDK"
        fi
    fi

    # Se não encontrar JDK 17+, baixar a versão portátil do OpenJDK 17
    if [ -z "$FOUND_JDK" ]; then
        echo -e "${YELLOW}⚙️ JDK 17+ não encontrado. Baixando OpenJDK 17 em $HOME/.java-sdk...${NC}"
        mkdir -p "$HOME/.java-sdk"
        curl -sL "https://github.com/adoptium/temurin17-binaries/releases/download/jdk-17.0.12%2B7/OpenJDK17U-jdk_x64_linux_hotspot_17.0.12_7.tar.gz" | tar -xz -C "$HOME/.java-sdk/"
        FOUND_JDK=$(find "$HOME/.java-sdk" -maxdepth 2 -name "java" -type f -path "*/bin/java" 2>/dev/null | head -n 1 | sed 's|/bin/java||')
    fi

    if [ -n "$FOUND_JDK" ]; then
        export JAVA_HOME="$FOUND_JDK"
        export PATH="$JAVA_HOME/bin:$PATH"
        echo -e "${GREEN}✅ JDK 17+ configurado em: $JAVA_HOME${NC}"
    else
        echo -e "${RED}❌ Erro: Não foi possível configurar o JDK 17+.${NC}"
        exit 1
    fi
}

# Configurar/Verificar Android SDK
setup_android_env() {
    if [ -z "$ANDROID_HOME" ] && [ -z "$ANDROID_SDK_ROOT" ]; then
        CANDIDATE_ANDROID_PATHS=(
            "$HOME/00_code/sdk-android"
            "$HOME/Android/Sdk"
            "$HOME/Android/sdk"
            "$HOME/.android-sdk"
            "/usr/lib/android-sdk"
            "/opt/android-sdk"
        )

        for sdk_path in "${CANDIDATE_ANDROID_PATHS[@]}"; do
            if [ -d "$sdk_path" ]; then
                export ANDROID_HOME="$sdk_path"
                export ANDROID_SDK_ROOT="$sdk_path"
                export PATH="$ANDROID_HOME/platform-tools:$ANDROID_HOME/cmdline-tools/latest/bin:$PATH"
                echo -e "${GREEN}✅ Android SDK localizado em: $ANDROID_HOME${NC}"
                break
            fi
        done
    fi

    # Configurar local.properties no Android do client
    if [ -n "$ANDROID_HOME" ] && [ -d "$CLIENT_DIR/android" ]; then
        echo "sdk.dir=$ANDROID_HOME" > "$CLIENT_DIR/android/local.properties"
        if [ -n "$JAVA_HOME" ]; then
            echo "flutter.sdk=$HOME/.flutter-sdk" >> "$CLIENT_DIR/android/local.properties"
        fi
    fi
}

# Configurar/Verificar/Instalar Flutter SDK
setup_flutter_env() {
    # 1. Verificar se o flutter já está no PATH
    if command -v flutter &> /dev/null; then
        return 0
    fi

    echo -e "${YELLOW}⚠️ Flutter SDK não foi encontrado no PATH. Verificando instalações no sistema...${NC}"

    # Lista de caminhos comuns onde o Flutter SDK pode estar instalado
    CANDIDATE_PATHS=(
        "$HOME/flutter/bin"
        "$HOME/development/flutter/bin"
        "$HOME/sdk/flutter/bin"
        "$HOME/.flutter-sdk/bin"
        "$HOME/.local/share/flutter/bin"
        "$HOME/fvm/default/bin"
        "/opt/flutter/bin"
        "/usr/local/flutter/bin"
        "/snap/bin"
    )

    FOUND_FLUTTER=""
    for path_dir in "${CANDIDATE_PATHS[@]}"; do
        if [ -x "$path_dir/flutter" ]; then
            FOUND_FLUTTER="$path_dir"
            break
        fi
    done

    # 2. Se encontrado em algum caminho padrão, carregar no PATH
    if [ -n "$FOUND_FLUTTER" ]; then
        echo -e "${GREEN}✅ Flutter SDK localizado em: $FOUND_FLUTTER${NC}"
        export PATH="$FOUND_FLUTTER:$PATH"
        
        if [ -f "$HOME/.bashrc" ] && ! grep -q "$FOUND_FLUTTER" "$HOME/.bashrc"; then
            echo "" >> "$HOME/.bashrc"
            echo "# Flutter SDK PATH" >> "$HOME/.bashrc"
            echo "export PATH=\"$FOUND_FLUTTER:\$PATH\"" >> "$HOME/.bashrc"
            echo -e "${GREEN}💡 $FOUND_FLUTTER adicionado ao ~/.bashrc para sessões futuras.${NC}"
        fi
        return 0
    fi

    # 3. Se não encontrado em nenhum lugar, tratar a dependência baixando e instalando o Flutter SDK
    echo -e "${YELLOW}⚙️ Nenhuma instalação do Flutter SDK encontrada. Instalando Flutter SDK (versão estável) em $HOME/.flutter-sdk...${NC}"
    
    if ! command -v git &> /dev/null; then
        echo -e "${RED}❌ Erro: 'git' é necessário para instalar o Flutter SDK.${NC}"
        echo "Instale o git via: sudo apt-get install -y git"
        exit 1
    fi

    INSTALL_DIR="$HOME/.flutter-sdk"
    if [ ! -d "$INSTALL_DIR" ]; then
        git clone https://github.com/flutter/flutter.git -b stable "$INSTALL_DIR" --depth 1
    fi

    FLUTTER_BIN="$INSTALL_DIR/bin"
    export PATH="$FLUTTER_BIN:$PATH"

    if [ -f "$HOME/.bashrc" ] && ! grep -q ".flutter-sdk/bin" "$HOME/.bashrc"; then
        echo "" >> "$HOME/.bashrc"
        echo "# Flutter SDK Configuration" >> "$HOME/.bashrc"
        echo "export PATH=\"$FLUTTER_BIN:\$PATH\"" >> "$HOME/.bashrc"
        echo -e "${GREEN}💡 PATH do Flutter adicionado ao ~/.bashrc${NC}"
    fi

    echo -e "${GREEN}✅ Flutter SDK instalado e configurado com sucesso!${NC}"
    echo "Executando precache de ferramentas do Flutter..."
    flutter precache --android || true
}

# Função para gerar o APK (--apk)
build_apk() {
    echo -e "${BLUE}=== [CLIENT] Gerando APK para teste em dispositivo móvel ===${NC}"
    echo ""
    
    # 1. Tratar dependência do Flutter SDK
    setup_flutter_env

    # 2. Tratar dependência do Java/JDK (Garantindo JDK 17+)
    setup_java_env

    # 3. Tratar dependência do Android SDK (ANDROID_HOME)
    setup_android_env

    # 4. Aceitar licenças do Android SDK se necessário
    if [ -n "$ANDROID_HOME" ]; then
        echo "y" | flutter doctor --android-licenses &>/dev/null || true
    fi

    # 5. Navegar para o diretório do client
    if [ ! -d "$CLIENT_DIR" ] || [ ! -f "$CLIENT_DIR/pubspec.yaml" ]; then
        echo -e "${RED}❌ Erro: Diretório do client não encontrado em $CLIENT_DIR${NC}"
        exit 1
    fi

    cd "$CLIENT_DIR"

    echo -e "${GREEN}📦 Restaurando dependências do Flutter (pub get)...${NC}"
    flutter pub get

    # Definir modo de build (padrão debug para testes rápidos em dispositivos móveis)
    BUILD_MODE="debug"
    if [ "$1" == "--release" ]; then
        BUILD_MODE="release"
    fi

    echo -e "${GREEN}🚀 Compilando APK Android (modo $BUILD_MODE)...${NC}"
    flutter build apk --$BUILD_MODE --android-skip-build-dependency-validation

    APK_PATH="$CLIENT_DIR/build/app/outputs/flutter-apk/app-$BUILD_MODE.apk"
    if [ -f "$APK_PATH" ]; then
        APK_SIZE=$(du -h "$APK_PATH" | cut -f1)
        echo ""
        echo -e "${GREEN}✅ APK gerado com sucesso!${NC}"
        echo -e "📍 Localização: ${YELLOW}$APK_PATH${NC}"
        echo -e "📏 Tamanho: ${YELLOW}$APK_SIZE${NC}"
        echo ""
        echo "💡 Para instalar no dispositivo via ADB:"
        echo "   adb install -r \"$APK_PATH\""
    else
        echo -e "${RED}❌ Erro ao localizar o APK gerado em $APK_PATH${NC}"
        exit 1
    fi
}

# Função para iniciar o servidor (--start) e abrir a interface de configuração
start_server() {
    echo -e "${BLUE}=== [SERVER] Iniciando o servidor desktop e interface de configuração ===${NC}"
    echo ""

    # 1. Verificar dependências do sistema (.NET SDK)
    if ! command -v dotnet &> /dev/null; then
        echo -e "${RED}❌ Erro: .NET SDK não encontrado!${NC}"
        echo "Por favor, instale o .NET 8 SDK ou superior para executar o servidor."
        exit 1
    fi

    # 2. No Linux, verificar xdotool (necessário para macros de teclado/mouse)
    if [[ "$OSTYPE" == "linux"* ]]; then
        if ! command -v xdotool &> /dev/null; then
            echo -e "${YELLOW}⚠️  Aviso: 'xdotool' não encontrado no sistema!${NC}"
            echo "Ele é necessário para a simulação de teclas e macros no Linux."
            echo "Instale via: sudo apt-get install -y xdotool"
            echo ""
        fi
    fi

    # 3. Verificar se já está rodando via PID file
    if [ -f "$PID_FILE" ]; then
        OLD_PID=$(cat "$PID_FILE")
        if kill -0 "$OLD_PID" 2>/dev/null; then
            echo -e "${YELLOW}⚠️ O servidor já está em execução! (PID: $OLD_PID)${NC}"
            echo "Para reiniciar, primeiro encerre o servidor com: ./run.sh --stop"
            
            # Abrir interface de configuração mesmo se já estiver rodando
            echo ""
            echo -e "${BLUE}⚙️ Abrindo a interface de configuração da ferramenta...${NC}"
            if command -v xdg-open &> /dev/null && [ -n "$DISPLAY" ]; then
                (xdg-open "http://localhost:8767/api/qrcode" &>/dev/null &) || true
            fi
            exit 0
        else
            # Arquivo PID obsoleto
            rm -f "$PID_FILE"
        fi
    fi

    # Também verificar se existe processo ativo do MacroPadServer
    SERVER_PIDS=$(pgrep -f "MacroPadServer" 2>/dev/null || true)
    if [ -n "$SERVER_PIDS" ]; then
        echo -e "${YELLOW}⚠️  Detectado processo do MacroPadServer em execução (PIDs: $SERVER_PIDS).${NC}"
        echo "Para encerrar primeiro, execute: ./run.sh --stop"
        exit 0
    fi

    # 4. Limpar diretórios residuais de compilações legadas (ex: target do Tauri)
    if [ -d "$SERVER_DIR/target" ]; then
        echo -e "${YELLOW}🧹 Limpando resquícios de compilação antigos...${NC}"
        rm -rf "$SERVER_DIR/target"
    fi

    # 5. Compilar o servidor
    cd "$SERVER_DIR"
    echo -e "${GREEN}🔨 Compilando o servidor (.NET)...${NC}"
    dotnet build -c Debug > /dev/null

    # 6. Definir modo de execução (com UI de configuração se houver DISPLAY desktop)
    SERVER_ARGS=""
    HAS_UI=0
    if [ -n "$DISPLAY" ] || [ -n "$WAYLAND_DISPLAY" ]; then
        HAS_UI=1
        echo -e "${GREEN}🖥️  Modo com Interface Gráfica ativado.${NC}"
    else
        SERVER_ARGS="--no-ui"
        echo -e "${YELLOW}ℹ️ Ambiente sem DISPLAY. Servidor iniciando em modo headless/background (--no-ui)...${NC}"
    fi

    # 7. Executar o servidor
    echo -e "${GREEN}🚀 Subindo o servidor em background...${NC}"
    
    EXECUTABLE="$SERVER_DIR/bin/Debug/net8.0/MacroPadServer"
    if [ -f "$EXECUTABLE" ]; then
        nohup "$EXECUTABLE" $SERVER_ARGS > "$LOG_FILE" 2>&1 &
        SERVER_PID=$!
    else
        nohup dotnet run --no-build -- $SERVER_ARGS > "$LOG_FILE" 2>&1 &
        SERVER_PID=$!
    fi

    echo "$SERVER_PID" > "$PID_FILE"

    # Aguardar 2 segundos para verificar se o processo iniciou corretamente
    sleep 2
    if kill -0 "$SERVER_PID" 2>/dev/null; then
        echo -e "${GREEN}✅ Servidor iniciado com sucesso!${NC}"
        echo -e "🆔 PID: ${YELLOW}$SERVER_PID${NC}"
        echo -e "📜 Log: ${YELLOW}$LOG_FILE${NC}"
        echo -e "📡 Portas de escuta: UDP ${YELLOW}8765${NC} (Descoberta) | WebSocket ${YELLOW}8766${NC} (Conexão) | HTTP ${YELLOW}8767${NC} (QR Code)"
        
        echo ""
        echo -e "${BLUE}⚙️ Interface de Configuração da Ferramenta:${NC}"
        if [ $HAS_UI -eq 1 ]; then
            echo -e "  - 🖥️  Janela Desktop Principal / Configurações: ${GREEN}Aberta${NC}"
        fi
        echo -e "  - 🌐 URL do QR Code / Pareamento HTTP: ${YELLOW}http://localhost:8767/api/qrcode${NC}"
        echo -e "  - 📄 API de Dados da Configuração: ${YELLOW}http://localhost:8767/api/qrcode/data${NC}"

        # Abrir automaticamente a interface de configuração no navegador padrão do sistema se houver ambiente gráfico
        if command -v xdg-open &> /dev/null && [ -n "$DISPLAY" ]; then
            (xdg-open "http://localhost:8767/api/qrcode" &>/dev/null &) || true
        elif command -v python3 &> /dev/null && [ -n "$DISPLAY" ]; then
            (python3 -m webbrowser "http://localhost:8767/api/qrcode" &>/dev/null &) || true
        fi
    else
        echo -e "${RED}❌ Falha ao iniciar o servidor. Verifique os logs em $LOG_FILE:${NC}"
        cat "$LOG_FILE"
        rm -f "$PID_FILE"
        exit 1
    fi
}

# Função para parar o servidor (--stop)
stop_server() {
    echo -e "${BLUE}=== [SERVER] Derrubando o servidor desktop ===${NC}"
    echo ""

    STOPPED=0

    # 1. Parar via arquivo PID
    if [ -f "$PID_FILE" ]; then
        PID=$(cat "$PID_FILE")
        if kill -0 "$PID" 2>/dev/null; then
            echo -e "${YELLOW}⏳ Enviando sinal de encerramento para o PID $PID...${NC}"
            kill "$PID" 2>/dev/null || true
            
            # Aguardar até 5 segundos para encerramento gracioso
            for i in {1..5}; do
                if ! kill -0 "$PID" 2>/dev/null; then
                    break
                fi
                sleep 1
            done

            # Forçar encerramento se ainda estiver rodando
            if kill -0 "$PID" 2>/dev/null; then
                echo -e "${YELLOW}⚠️ Encerrando forçadamente (SIGKILL)...${NC}"
                kill -9 "$PID" 2>/dev/null || true
            fi
            STOPPED=1
        fi
        rm -f "$PID_FILE"
    fi

    # 2. Buscar outros processos remanescentes do MacroPadServer
    PIDS=$(pgrep -f "MacroPadServer" 2>/dev/null || true)
    if [ -n "$PIDS" ]; then
        for p in $PIDS; do
            echo -e "${YELLOW}⏳ Encerrando processo remanescente (PID $p)...${NC}"
            kill "$p" 2>/dev/null || true
            STOPPED=1
        done
    fi

    if [ $STOPPED -eq 1 ]; then
        echo -e "${GREEN}✅ Servidor derrubado com sucesso.${NC}"
    else
        echo -e "${GREEN}ℹ️ Nenhum servidor MacroPadServer em execução foi encontrado.${NC}"
    fi
}

# Função para checar status do servidor (--status)
status_server() {
    echo -e "${BLUE}=== [SERVER] Status do Servidor ===${NC}"
    echo ""

    RUNNING=0
    if [ -f "$PID_FILE" ]; then
        PID=$(cat "$PID_FILE")
        if kill -0 "$PID" 2>/dev/null; then
            echo -e "${GREEN}Status: EM EXECUÇÃO (PID: $PID)${NC}"
            echo -e "Log: $LOG_FILE"
            RUNNING=1
        fi
    fi

    if [ $RUNNING -eq 0 ]; then
        PIDS=$(pgrep -f "MacroPadServer" 2>/dev/null || true)
        if [ -n "$PIDS" ]; then
            echo -e "${GREEN}Status: EM EXECUÇÃO (PIDs: $PIDS)${NC}"
            RUNNING=1
        fi
    fi

    if [ $RUNNING -eq 1 ]; then
        if [ -f "$LOG_FILE" ]; then
            echo ""
            echo "--- Últimas linhas do Log ---"
            tail -n 10 "$LOG_FILE"
        fi
    else
        echo -e "${RED}Status: PARADO (Servidor não está em execução)${NC}"
    fi
}

# Menu interativo se executado sem parâmetros
interactive_menu() {
    show_help
    echo "Selecione uma opção:"
    echo "1) Subir o servidor e abrir interface de configuração (--start)"
    echo "2) Derrubar o servidor (--stop)"
    echo "3) Gerar APK para teste mobile (--apk)"
    echo "4) Verificar status do servidor (--status)"
    echo "5) Sair"
    echo ""
    read -p "Opção [1-5]: " opt
    case $opt in
        1) start_server ;;
        2) stop_server ;;
        3) build_apk ;;
        4) status_server ;;
        5) exit 0 ;;
        *) echo -e "${RED}Opção inválida!${NC}"; exit 1 ;;
    esac
}

# Processamento de argumentos de linha de comando
case "$1" in
    --apk)
        build_apk "$2"
        ;;
    --start)
        start_server
        ;;
    --stop)
        stop_server
        ;;
    --status)
        status_server
        ;;
    --help|-h)
        show_help
        ;;
    "")
        interactive_menu
        ;;
    *)
        echo -e "${RED}Parâmetro desconhecido: $1${NC}"
        echo ""
        show_help
        exit 1
        ;;
esac
