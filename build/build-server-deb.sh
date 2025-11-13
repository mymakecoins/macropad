#!/bin/bash

# Script para gerar pacote .deb do servidor Macro Pad
# Requisitos: dpkg-deb, dotnet SDK 8.0+

set -e

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
SERVER_DIR="$PROJECT_ROOT/code/server"
BUILD_DIR="$PROJECT_ROOT/build"
PACKAGE_DIR="$BUILD_DIR/macropad-server-deb"
VERSION="1.0.0"
ARCH="amd64"

echo "🔨 Construindo pacote .deb do servidor..."

# Limpar builds anteriores
rm -rf "$PACKAGE_DIR"
mkdir -p "$PACKAGE_DIR"

# Criar estrutura de diretórios do pacote Debian
mkdir -p "$PACKAGE_DIR/DEBIAN"
mkdir -p "$PACKAGE_DIR/usr/bin"
mkdir -p "$PACKAGE_DIR/usr/lib/macropad-server"
mkdir -p "$PACKAGE_DIR/etc/macropad-server"
mkdir -p "$PACKAGE_DIR/usr/share/applications"

# Publicar aplicação .NET
echo "📦 Publicando aplicação .NET..."
cd "$SERVER_DIR"
dotnet publish -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o "$PACKAGE_DIR/usr/lib/macropad-server"

# Copiar arquivos de configuração
if [ -f "$SERVER_DIR/appsettings.json" ]; then
    cp "$SERVER_DIR/appsettings.json" "$PACKAGE_DIR/etc/macropad-server/appsettings.json"
fi

# Criar script wrapper para executar o servidor
cat > "$PACKAGE_DIR/usr/bin/macropad-server" << 'EOF'
#!/bin/bash
exec /usr/lib/macropad-server/MacroPadServer "$@"
EOF
chmod +x "$PACKAGE_DIR/usr/bin/macropad-server"

# Criar arquivo .desktop para aplicação
cat > "$PACKAGE_DIR/usr/share/applications/macropad-server.desktop" << EOF
[Desktop Entry]
Name=Macro Pad Server
Comment=Servidor para Macro Pad Virtual
Exec=/usr/bin/macropad-server
Icon=application-default-icon
Terminal=false
Type=Application
Categories=Utility;System;
EOF

# Criar arquivo de controle do pacote Debian
cat > "$PACKAGE_DIR/DEBIAN/control" << EOF
Package: macropad-server
Version: $VERSION
Section: utils
Priority: optional
Architecture: $ARCH
Depends: libc6 (>= 2.28), libssl3 (>= 3.0.0), xdotool
Maintainer: Macro Pad Team <team@macropad.local>
Description: Macro Pad Virtual - Servidor Desktop
 Servidor desktop para o sistema Macro Pad Virtual.
 Permite controle remoto via WebSocket e USB Serial.
Homepage: https://github.com/macropad/macro-pad
EOF

# Criar script de pós-instalação
cat > "$PACKAGE_DIR/DEBIAN/postinst" << 'EOF'
#!/bin/bash
set -e

# Criar diretório de dados do usuário se não existir
if [ ! -d "$HOME/.config/macropad-server" ]; then
    mkdir -p "$HOME/.config/macropad-server"
    # Copiar configuração padrão se não existir
    if [ ! -f "$HOME/.config/macropad-server/appsettings.json" ]; then
        cp /etc/macropad-server/appsettings.json "$HOME/.config/macropad-server/appsettings.json"
    fi
fi

# Verificar se xdotool está instalado
if ! command -v xdotool &> /dev/null; then
    echo "⚠️  Aviso: xdotool não está instalado. Instale com: sudo apt-get install xdotool"
fi

echo "✅ Macro Pad Server instalado com sucesso!"
echo "Execute com: macropad-server"
EOF
chmod +x "$PACKAGE_DIR/DEBIAN/postinst"

# Criar script de pré-remoção
cat > "$PACKAGE_DIR/DEBIAN/prerm" << 'EOF'
#!/bin/bash
set -e

# Parar serviço se estiver rodando (se configurado como serviço)
if systemctl is-active --quiet macropad-server 2>/dev/null; then
    systemctl stop macropad-server || true
fi

exit 0
EOF
chmod +x "$PACKAGE_DIR/DEBIAN/prerm"

# Construir o pacote .deb
echo "📦 Construindo pacote .deb..."
cd "$BUILD_DIR"
dpkg-deb --build macropad-server-deb "server.deb"

echo "✅ Pacote criado: $BUILD_DIR/server.deb"
echo "📦 Tamanho do pacote: $(du -h "$BUILD_DIR/server.deb" | cut -f1)"

