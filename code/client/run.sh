#!/bin/bash

# Script para executar o aplicativo Macro Pad Client

cd "$(dirname "$0")"

echo "=== Macro Pad Client - Executar ==="
echo ""

# Verificar se estamos no diretório correto
if [ ! -f "pubspec.yaml" ]; then
    echo "❌ Erro: pubspec.yaml não encontrado!"
    echo "Execute este script a partir do diretório code/client"
    exit 1
fi

# Verificar dispositivos disponíveis (sem erros se pipe quebrar)
echo "📱 Dispositivos disponíveis:"
flutter devices 2>/dev/null || true
echo ""

# Menu de opções
echo "Selecione a plataforma:"
echo "1) Linux (desktop)"
echo "2) Chrome (web)"
echo "3) Android (emulador/dispositivo)"
echo "4) Listar emuladores Android"
echo "5) Iniciar emulador Android"
echo ""
read -p "Opção [1-5]: " option

case $option in
    1)
        echo "🚀 Executando no Linux..."
        flutter run -d linux
        ;;
    2)
        echo "🚀 Executando no Chrome..."
        flutter run -d chrome
        ;;
    3)
        echo "🚀 Executando no Android..."
        # Verificar se há emulador/dispositivo disponível e pegar o ID
        # O ID está no segundo campo quando separamos por "•"
        android_device=$(flutter devices 2>/dev/null | grep -E "android|emulator" | head -1 | awk -F '•' '{print $2}' | xargs)
        if [ -n "$android_device" ] && [ "$android_device" != "" ]; then
            echo "📱 Dispositivo Android encontrado: $android_device"
            echo "🚀 Iniciando aplicativo..."
            flutter run -d "$android_device"
        else
            echo "❌ Nenhum dispositivo/emulador Android encontrado!"
            echo "💡 Execute a opção 5 para iniciar um emulador primeiro."
            echo ""
            echo "Dispositivos disponíveis:"
            flutter devices 2>/dev/null | grep -v "devices found" || true
            exit 1
        fi
        ;;
    4)
        echo "📱 Listando emuladores Android..."
        flutter emulators
        echo ""
        read -p "Pressione Enter para continuar..."
        ;;
    5)
        echo "📱 Iniciando emulador Android..."
        echo "Emuladores disponíveis:"
        flutter emulators 2>/dev/null || true
        echo ""
        read -p "Digite o ID do emulador (ou Enter para usar o primeiro): " emulator_id
        if [ -z "$emulator_id" ]; then
            # Pegar o primeiro emulador da lista (primeira linha após "available emulator")
            emulator_id=$(flutter emulators 2>/dev/null | grep -A 100 "available emulator" | grep -E "^[A-Za-z0-9_]" | head -1 | awk '{print $1}')
        fi
        if [ -n "$emulator_id" ]; then
            echo "🚀 Iniciando emulador: $emulator_id"
            flutter emulators --launch "$emulator_id" 2>/dev/null &
            echo "⏳ Aguardando emulador iniciar..."
            echo "   (Isso pode levar 30-60 segundos)"
            
            # Aguardar até que o emulador apareça na lista de dispositivos
            max_attempts=60
            attempt=0
            while [ $attempt -lt $max_attempts ]; do
                sleep 2
                android_device=$(flutter devices 2>/dev/null | grep -E "android|emulator" | head -1 | awk -F '•' '{print $2}' | xargs)
                if [ -n "$android_device" ] && [ "$android_device" != "" ]; then
                    echo "✅ Emulador iniciado: $android_device"
                    echo "💡 Agora execute a opção 3 para rodar o app."
                    exit 0
                fi
                attempt=$((attempt + 1))
                if [ $((attempt % 5)) -eq 0 ]; then
                    echo "   Ainda aguardando... ($attempt/${max_attempts})"
                fi
            done
            echo "⚠️  Tempo limite atingido. O emulador pode ainda estar iniciando."
            echo "💡 Execute 'flutter devices' para verificar o status."
        else
            echo "❌ Nenhum emulador encontrado!"
        fi
        ;;
    *)
        echo "❌ Opção inválida!"
        exit 1
        ;;
esac

