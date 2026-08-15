#!/bin/bash

# Script para gerar APK do cliente Macro Pad
# Requisitos: Flutter SDK 3.0+, Android SDK

set -e

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
CLIENT_DIR="$PROJECT_ROOT/code/client"
BUILD_DIR="$PROJECT_ROOT/build"

echo "🔨 Construindo APK do cliente..."

# Verificar se Flutter está instalado
if ! command -v flutter &> /dev/null; then
    echo "❌ Erro: Flutter não está instalado ou não está no PATH"
    exit 1
fi

# Navegar para o diretório do cliente
cd "$CLIENT_DIR"

# Verificar dependências Flutter
echo "📦 Verificando dependências..."
flutter pub get

# Limpar builds anteriores
echo "🧹 Limpando builds anteriores..."
flutter clean

# Construir APK de release
echo "🔨 Construindo APK de release..."
flutter build apk --release

# Copiar APK para o diretório de build
mkdir -p "$BUILD_DIR"
APK_PATH="$CLIENT_DIR/build/app/outputs/flutter-apk/app-release.apk"

if [ -f "$APK_PATH" ]; then
    cp "$APK_PATH" "$BUILD_DIR/client.apk"
    echo "✅ APK criado: $BUILD_DIR/client.apk"
    echo "📦 Tamanho do APK: $(du -h "$BUILD_DIR/client.apk" | cut -f1)"
    
    # Mostrar informações do APK
    echo ""
    echo "📱 Informações do APK:"
    if command -v aapt &> /dev/null; then
        aapt dump badging "$BUILD_DIR/client.apk" | grep -E "package:|versionCode:|versionName:" || true
    fi
else
    echo "❌ Erro: APK não foi gerado em $APK_PATH"
    exit 1
fi





