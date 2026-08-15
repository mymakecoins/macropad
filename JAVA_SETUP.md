# Configuração do Java JDK 17

Este guia ajuda a resolver o alerta do Cursor sobre a necessidade do JDK 17 ou superior.

## Opção 1: Instalação Automática (Recomendada)

Execute o script fornecido para instalar e configurar o Java automaticamente:

```bash
chmod +x setup-java.sh
./setup-java.sh
```

Após a execução, recarregue o Cursor ou execute `source ~/.bashrc` para aplicar as mudanças.

## Opção 2: Instalação Manual

### 1. Instalar o OpenJDK 17

```bash
sudo apt update
sudo apt install -y openjdk-17-jdk
```

### 2. Verificar a instalação

```bash
java -version
javac -version
```

### 3. Configurar JAVA_HOME

O caminho padrão do OpenJDK 17 no Ubuntu é:
```
/usr/lib/jvm/java-17-openjdk-amd64
```

Adicione ao seu `~/.bashrc`:

```bash
echo 'export JAVA_HOME=/usr/lib/jvm/java-17-openjdk-amd64' >> ~/.bashrc
echo 'export PATH=$JAVA_HOME/bin:$PATH' >> ~/.bashrc
source ~/.bashrc
```

### 4. Verificar a configuração

```bash
echo $JAVA_HOME
java -version
```

## Opção 3: Configuração apenas no Workspace (Já configurado)

Já foi criado um arquivo `.vscode/settings.json` que configura o Java apenas para este workspace. Isso deve resolver o alerta do Cursor após a instalação do JDK.

**Nota:** Você ainda precisa instalar o JDK 17 usando uma das opções acima. O arquivo de configuração apenas informa ao Cursor onde encontrar o Java após a instalação.

## Verificação Final

Após instalar o Java, verifique se tudo está funcionando:

```bash
java -version
# Deve mostrar: openjdk version "17.x.x"
```

No Cursor, o alerta deve desaparecer após:
1. Instalar o JDK 17
2. Recarregar a janela do Cursor (Ctrl+Shift+P → "Reload Window")

## Solução de Problemas

Se o alerta persistir após a instalação:

1. Verifique se o caminho em `.vscode/settings.json` está correto:
   ```bash
   ls -la /usr/lib/jvm/java-17-openjdk-amd64
   ```

2. Se o caminho for diferente, atualize o arquivo `.vscode/settings.json` com o caminho correto.

3. Recarregue a janela do Cursor.

