# Troubleshooting - Macro Pad Client

## Problema: "No supported devices found with name or id matching 'android'"

### Causa
O Flutter não reconhece `-d android` quando há um emulador específico rodando. É necessário usar o ID específico do dispositivo (ex: `emulator-5554`).

### Solução
O script `run.sh` foi atualizado para:
1. Detectar automaticamente o ID do dispositivo Android/emulador
2. Usar o ID específico ao invés de "android" genérico
3. Tratar erros de "Broken pipe" ao listar dispositivos

### Como usar

```bash
cd code/client
./run.sh
# Selecione opção 3 para executar no Android
```

O script agora:
- ✅ Detecta automaticamente o emulador/dispositivo Android
- ✅ Usa o ID correto (ex: `emulator-5554`)
- ✅ Trata erros de forma adequada
- ✅ Aguarda o emulador estar pronto antes de continuar

## Problema: Emulador não aparece na lista de dispositivos

### Solução

1. **Aguardar mais tempo**: Emuladores podem levar 1-2 minutos para iniciar completamente

2. **Verificar se o emulador está rodando**:
   ```bash
   flutter devices
   ```

3. **Reiniciar ADB** (Android Debug Bridge):
   ```bash
   adb kill-server
   adb start-server
   flutter devices
   ```

4. **Usar o script melhorado**: A opção 5 do script agora aguarda o emulador estar pronto

## Problema: Erro "Broken pipe" ao listar dispositivos

### Causa
Erro ocorre quando o pipe entre comandos é interrompido.

### Solução
O script foi atualizado para tratar esses erros com `2>/dev/null || true`.

## Execução Manual (se o script não funcionar)

Se preferir executar manualmente:

```bash
# 1. Listar dispositivos
flutter devices

# 2. Executar no dispositivo específico
flutter run -d emulator-5554
# (Substitua emulator-5554 pelo ID do seu dispositivo)
```

## Verificar Status do Android SDK

```bash
flutter doctor -v
```

Se houver problemas com licenças:
```bash
flutter doctor --android-licenses
# Pressione 'y' para aceitar todas as licenças
```

## Logs e Debug

Para ver logs detalhados:
```bash
flutter run -d emulator-5554 -v
```

Para limpar cache e recompilar:
```bash
flutter clean
flutter pub get
flutter run -d emulator-5554
```

