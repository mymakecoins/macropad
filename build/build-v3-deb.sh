#!/bin/bash

# Script de Empacotamento Debian (.deb) Autocontido do Macro Pad v3 para Ubuntu 24.04 LTS (x64)
# Requisitos: dpkg-deb, dotnet SDK 10.0+

set -e

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
SERVER_PROJECT="$PROJECT_ROOT/code/v3/server/src/MacroPad.Api/MacroPad.Api.csproj"
BUILD_DIR="$PROJECT_ROOT/build"
PACKAGE_DIR="$BUILD_DIR/macropad-v3-deb"
VERSION="3.0.0"
ARCH="amd64"
OUTPUT_DEB="$BUILD_DIR/macropad-v3-server-ubuntu2404-$ARCH.deb"

echo "🚀 Iniciando build e empacotamento .deb do Macro Pad v3..."

# 1. Limpar diretórios anteriores
rm -rf "$PACKAGE_DIR" "$OUTPUT_DEB"
mkdir -p "$PACKAGE_DIR/DEBIAN"
mkdir -p "$PACKAGE_DIR/usr/bin"
mkdir -p "$PACKAGE_DIR/usr/lib/macropad"
mkdir -p "$PACKAGE_DIR/usr/share/applications"
mkdir -p "$PACKAGE_DIR/usr/lib/systemd/user"

# 2. Publicar aplicação .NET 10 self-contained para linux-x64
echo "📦 Compilando aplicação em modo self-contained (linux-x64)..."
dotnet publish "$SERVER_PROJECT" \
    -c Release \
    -r linux-x64 \
    --self-contained true \
    -p:PublishSingleFile=true \
    -p:IncludeNativeLibrariesForSelfExtract=true \
    -o "$PACKAGE_DIR/usr/lib/macropad"

# 3. Criar script launcher em /usr/bin/macropad
echo "📝 Criando script de atalho /usr/bin/macropad..."
cat > "$PACKAGE_DIR/usr/bin/macropad" << 'EOF'
#!/bin/bash
exec /usr/lib/macropad/MacroPad.Api "$@"
EOF
chmod +x "$PACKAGE_DIR/usr/bin/macropad"

# 4. Criar atalho de aplicativo XDG em /usr/share/applications/macropad-v3.desktop
echo "🖥️ Criando atalho XDG desktop..."
cat > "$PACKAGE_DIR/usr/share/applications/macropad-v3.desktop" << EOF
[Desktop Entry]
Name=Macro Pad v3
Comment=Servidor Server-Centric do Macro Pad
Exec=/usr/bin/macropad
Icon=application-default-icon
Terminal=false
Type=Application
Categories=Utility;System;
EOF

# 5. Copiar arquivo de serviço systemd de usuário
echo "⚙️ Instalando serviço systemd de usuário (usr/lib/systemd/user/macropad.service)..."
cp "$BUILD_DIR/macropad.service" "$PACKAGE_DIR/usr/lib/systemd/user/macropad.service"
chmod 644 "$PACKAGE_DIR/usr/lib/systemd/user/macropad.service"

# 6. Criar arquivo de controle do pacote Debian
echo "📄 Gerando DEBIAN/control..."
cat > "$PACKAGE_DIR/DEBIAN/control" << EOF
Package: macropad-v3-server
Version: $VERSION
Section: utils
Priority: optional
Architecture: $ARCH
Depends: libc6 (>= 2.38), libssl3 (>= 3.0.0)
Maintainer: Macro Pad Team <team@macropad.local>
Description: Macro Pad Server-Centric v3 (Ubuntu 24.04 LTS x64)
 Servidor local de automacao de macros para estações Linux.
 Suporta REST API v1, WebSocket v1 em tempo real, pareamento QR Code/PIN,
 interface desktop Avalonia 12.1 e serviço systemd de usuario com hardening.
 Operacao 100% local sem elevacao de privilegios.
EOF

# 7. Criar scripts postinst e prerm
cat > "$PACKAGE_DIR/DEBIAN/postinst" << 'EOF'
#!/bin/bash
set -e
echo "✅ Macro Pad v3 Server instalado com sucesso!"
echo "Para executar via terminal: macropad"
echo "Para ativar como serviço de segundo plano (systemd):"
echo "  systemctl --user daemon-reload"
echo "  systemctl --user enable --now macropad.service"
EOF
chmod +x "$PACKAGE_DIR/DEBIAN/postinst"

cat > "$PACKAGE_DIR/DEBIAN/prerm" << 'EOF'
#!/bin/bash
set -e
if command -v systemctl >/dev/null 2>&1; then
    systemctl --user stop macropad.service 2>/dev/null || true
fi
exit 0
EOF
chmod +x "$PACKAGE_DIR/DEBIAN/prerm"

# 8. Construir o pacote .deb com dpkg-deb
echo "🛠️ Gerando arquivo .deb..."
dpkg-deb --build "$PACKAGE_DIR" "$OUTPUT_DEB"

echo "🎉 Pacote criado com sucesso: $OUTPUT_DEB"
echo "📊 Tamanho do pacote: $(du -h "$OUTPUT_DEB" | cut -f1)"
