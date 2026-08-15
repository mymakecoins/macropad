#!/bin/bash

# Script principal para gerar todos os instaladores
# Gera: server.deb e client.apk

set -e

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
BUILD_DIR="$PROJECT_ROOT/build"

echo "🚀 Gerando instaladores do Macro Pad Virtual..."
echo ""

# Criar diretório de build
mkdir -p "$BUILD_DIR"

# Gerar servidor .deb
echo "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━"
echo "📦 Gerando server.deb..."
echo "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━"
"$SCRIPT_DIR/build-server-deb.sh"

echo ""
echo "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━"
echo "📱 Gerando client.apk..."
echo "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━"
"$SCRIPT_DIR/build-client-apk.sh"

echo ""
echo "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━"
echo "✅ Todos os instaladores foram gerados!"
echo "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━"
echo ""
echo "📦 Instaladores disponíveis em: $BUILD_DIR"
echo "   - server.deb"
echo "   - client.apk"
echo ""
ls -lh "$BUILD_DIR"/*.{deb,apk} 2>/dev/null || true





