#!/bin/bash

# Script para instalar e configurar o JDK 17

set -e

echo "=== Instalando OpenJDK 17 ==="
sudo apt update
sudo apt install -y openjdk-17-jdk

echo ""
echo "=== Verificando instalação ==="
java -version
javac -version

echo ""
echo "=== Configurando JAVA_HOME ==="
# Tentar encontrar o JAVA_HOME de várias formas
if [ -d "/usr/lib/jvm/java-17-openjdk-amd64" ]; then
    JAVA_HOME_PATH="/usr/lib/jvm/java-17-openjdk-amd64"
elif [ -d "/usr/lib/jvm/java-17-openjdk" ]; then
    JAVA_HOME_PATH="/usr/lib/jvm/java-17-openjdk"
else
    # Fallback: usar o caminho do java
    JAVA_HOME_PATH=$(readlink -f /usr/bin/java | sed "s:bin/java::")
fi
echo "JAVA_HOME detectado: $JAVA_HOME_PATH"

# Adicionar ao ~/.bashrc se não existir
if ! grep -q "JAVA_HOME" ~/.bashrc; then
    echo "" >> ~/.bashrc
    echo "# Java Configuration" >> ~/.bashrc
    echo "export JAVA_HOME=$JAVA_HOME_PATH" >> ~/.bashrc
    echo "export PATH=\$JAVA_HOME/bin:\$PATH" >> ~/.bashrc
    echo "JAVA_HOME adicionado ao ~/.bashrc"
else
    echo "JAVA_HOME já está configurado no ~/.bashrc"
fi

# Configurar para a sessão atual
export JAVA_HOME=$JAVA_HOME_PATH
export PATH=$JAVA_HOME/bin:$PATH

echo ""
echo "=== Configuração concluída ==="
echo "JAVA_HOME: $JAVA_HOME"
echo ""
echo "Para aplicar as mudanças na sessão atual, execute:"
echo "  source ~/.bashrc"
echo ""
echo "Ou feche e abra um novo terminal."

