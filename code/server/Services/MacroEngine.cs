using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using MacroPadServer.Models;
using Microsoft.Extensions.Logging;
using Action = MacroPadServer.Models.Action;

namespace MacroPadServer.Services;

public class MacroEngine
{
    private readonly ILogger<MacroEngine> _logger;
    private readonly Dictionary<string, Profile> _profiles;

    public MacroEngine(ILogger<MacroEngine> logger)
    {
        _logger = logger;
        _profiles = new Dictionary<string, Profile>();
    }

    public async Task ExecuteMacroAsync(string buttonId)
    {
        try
        {
            var profile = GetCurrentProfile();
            if (profile == null)
            {
                throw new Exception("Nenhum perfil disponível");
            }

            var currentPageId = profile.CurrentPageId ?? profile.Pages.FirstOrDefault()?.Id;
            if (string.IsNullOrEmpty(currentPageId))
            {
                throw new Exception("Página não encontrada");
            }

            var page = profile.Pages.FirstOrDefault(p => p.Id == currentPageId);
            if (page == null)
            {
                throw new Exception("Página não encontrada");
            }

            var button = page.Buttons.FirstOrDefault(b => b.Id == buttonId);
            if (button == null)
            {
                throw new Exception($"Botão não encontrado: {buttonId}");
            }

            _logger.LogInformation("Executando macro para botão: {ButtonId}", buttonId);

            // Executar todas as ações do botão
            foreach (var action in button.Actions)
            {
                await ExecuteActionAsync(action);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao executar macro {ButtonId}", buttonId);
            throw;
        }
    }

    private async Task ExecuteActionAsync(Action action)
    {
        try
        {
            switch (action.ActionType)
            {
                case ActionType.KeyboardShortcut:
                    await ExecuteKeyboardShortcutAsync(action);
                    break;
                case ActionType.Text:
                    await ExecuteTextAsync(action);
                    break;
                case ActionType.SystemCommand:
                    await ExecuteSystemCommandAsync(action);
                    break;
                case ActionType.Delay:
                    await ExecuteDelayAsync(action);
                    break;
                case ActionType.NavigateToPage:
                    // Navegação é tratada no cliente
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao executar ação {ActionId}", action.Id);
            throw;
        }
    }

    private async Task ExecuteKeyboardShortcutAsync(Action action)
    {
        if (!action.Parameters.TryGetValue("keys", out var keysValue) || keysValue == null)
        {
            return;
        }

        // Converter para lista de strings
        var keysList = new List<string>();
        
        // Se for JsonElement
        if (keysValue is JsonElement jsonElement && jsonElement.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in jsonElement.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String)
                {
                    keysList.Add(item.GetString() ?? string.Empty);
                }
            }
        }
        // Se for uma lista ou array
        else if (keysValue is IEnumerable<object> enumerable)
        {
            foreach (var item in enumerable)
            {
                keysList.Add(item?.ToString() ?? string.Empty);
            }
        }
        // Se for uma string única
        else if (keysValue is string keyStr)
        {
            keysList.Add(keyStr);
        }

        if (keysList.Count == 0)
        {
            return;
        }

        // Executar atalho de teclado usando xdotool (Linux) ou outras ferramentas
        await ExecuteKeyboardShortcutCrossPlatformAsync(keysList);
    }

    private async Task ExecuteKeyboardShortcutCrossPlatformAsync(List<string> keys)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            await ExecuteKeyboardShortcutLinuxAsync(keys);
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            await ExecuteKeyboardShortcutWindowsAsync(keys);
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
        {
            await ExecuteKeyboardShortcutMacOSAsync(keys);
        }
        else
        {
            _logger.LogWarning("Plataforma não suportada para simulação de teclado");
        }
    }

    private async Task ExecuteKeyboardShortcutLinuxAsync(List<string> keys)
    {
        try
        {
            // Usar xdotool para simular teclas no Linux
            var keyString = string.Join("+", keys.Select(k => MapKeyToXdotool(k)));
            var processInfo = new ProcessStartInfo
            {
                FileName = "xdotool",
                Arguments = $"key {keyString}",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            using var process = Process.Start(processInfo);
            if (process != null)
            {
                await process.WaitForExitAsync();
                if (process.ExitCode != 0)
                {
                    var error = await process.StandardError.ReadToEndAsync();
                    _logger.LogError("Erro ao executar xdotool: {Error}", error);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao executar atalho de teclado no Linux");
            throw;
        }
    }

    private async Task ExecuteKeyboardShortcutWindowsAsync(List<string> keys)
    {
        try
        {
            // Usar PowerShell para simular teclas no Windows
            var keyCodes = keys.Select(k => MapKeyToWindowsVirtualKey(k)).ToList();
            var script = $@"
                Add-Type -TypeDefinition @'
                    using System;
                    using System.Runtime.InteropServices;
                    public class Keyboard {{
                        [DllImport(""user32.dll"")]
                        public static extern void keybd_event(byte bVk, byte bScan, int dwFlags, int dwExtraInfo);
                        public const int KEYEVENTF_KEYUP = 0x02;
                    }}
'@
                {string.Join("\n", keyCodes.Select((kc, i) => 
                    $"[Keyboard]::keybd_event({kc}, 0, 0, 0); Start-Sleep -Milliseconds 10"))}
                {string.Join("\n", keyCodes.AsEnumerable().Reverse().Select((kc, i) => 
                    $"[Keyboard]::keybd_event({kc}, 0, [Keyboard]::KEYEVENTF_KEYUP, 0); Start-Sleep -Milliseconds 10"))}
            ";

            var processInfo = new ProcessStartInfo
            {
                FileName = "powershell",
                Arguments = $"-Command \"{script}\"",
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(processInfo);
            if (process != null)
            {
                await process.WaitForExitAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao executar atalho de teclado no Windows");
            throw;
        }
    }

    private async Task ExecuteKeyboardShortcutMacOSAsync(List<string> keys)
    {
        try
        {
            // Usar osascript ou cliclick para simular teclas no macOS
            var keyString = string.Join("+", keys.Select(k => MapKeyToMacOS(k)));
            var script = $@"tell application ""System Events"" to keystroke ""{keyString}""";

            var processInfo = new ProcessStartInfo
            {
                FileName = "osascript",
                Arguments = $"-e \"{script}\"",
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(processInfo);
            if (process != null)
            {
                await process.WaitForExitAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao executar atalho de teclado no macOS");
            throw;
        }
    }

    private async Task ExecuteTextAsync(Action action)
    {
        if (!action.Parameters.TryGetValue("text", out var textValue) || textValue == null)
        {
            return;
        }

        var text = textValue switch
        {
            JsonElement jsonElement when jsonElement.ValueKind == JsonValueKind.String => jsonElement.GetString() ?? string.Empty,
            string str => str,
            _ => textValue.ToString() ?? string.Empty
        };

        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            // Usar xdotool para digitar texto
            var processInfo = new ProcessStartInfo
            {
                FileName = "xdotool",
                Arguments = $"type \"{text}\"",
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(processInfo);
            if (process != null)
            {
                await process.WaitForExitAsync();
            }
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            // Usar PowerShell para digitar texto no Windows
            var script = $@"
                Add-Type -AssemblyName System.Windows.Forms
                [System.Windows.Forms.SendKeys]::SendWait(""{text.Replace("\"", "\"\"")}"")
            ";

            var processInfo = new ProcessStartInfo
            {
                FileName = "powershell",
                Arguments = $"-Command \"{script}\"",
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(processInfo);
            if (process != null)
            {
                await process.WaitForExitAsync();
            }
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
        {
            var script = $@"tell application ""System Events"" to keystroke ""{text}""";
            var processInfo = new ProcessStartInfo
            {
                FileName = "osascript",
                Arguments = $"-e \"{script}\"",
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(processInfo);
            if (process != null)
            {
                await process.WaitForExitAsync();
            }
        }
    }

    private async Task ExecuteSystemCommandAsync(Action action)
    {
        if (!action.Parameters.TryGetValue("command", out var commandValue) || commandValue == null)
        {
            return;
        }

        var command = commandValue switch
        {
            JsonElement jsonElement when jsonElement.ValueKind == JsonValueKind.String => jsonElement.GetString() ?? string.Empty,
            string str => str,
            _ => commandValue.ToString() ?? string.Empty
        };

        if (string.IsNullOrEmpty(command))
        {
            return;
        }

        try
        {
            ProcessStartInfo processInfo;

            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                processInfo = new ProcessStartInfo
                {
                    FileName = "cmd",
                    Arguments = $"/C {command}",
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
            }
            else
            {
                processInfo = new ProcessStartInfo
                {
                    FileName = "/bin/sh",
                    Arguments = $"-c \"{command}\"",
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
            }

            using var process = Process.Start(processInfo);
            if (process != null)
            {
                await process.WaitForExitAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao executar comando do sistema: {Command}", command);
            throw;
        }
    }

    private async Task ExecuteDelayAsync(Action action)
    {
        if (!action.Parameters.TryGetValue("milliseconds", out var msValue) || msValue == null)
        {
            return;
        }

        int milliseconds = 0;
        if (msValue is JsonElement jsonElement && jsonElement.ValueKind == JsonValueKind.Number)
        {
            milliseconds = jsonElement.GetInt32();
        }
        else if (msValue is int intValue)
        {
            milliseconds = intValue;
        }
        else if (int.TryParse(msValue.ToString(), out var parsed))
        {
            milliseconds = parsed;
        }

        if (milliseconds > 0)
        {
            await Task.Delay(milliseconds);
        }
    }

    private Profile? GetCurrentProfile()
    {
        // Retorna o primeiro perfil disponível
        // TODO: Implementar seleção de perfil ativo
        return _profiles.Values.FirstOrDefault();
    }

    // Mapeamento de teclas
    private string MapKeyToXdotool(string key)
    {
        return key.ToUpper() switch
        {
            "CTRL" or "CONTROL" => "ctrl",
            "SHIFT" => "shift",
            "ALT" => "alt",
            "META" or "CMD" or "WIN" => "super",
            "ENTER" => "Return",
            "SPACE" => "space",
            "TAB" => "Tab",
            "ESC" or "ESCAPE" => "Escape",
            "BACKSPACE" => "BackSpace",
            "DELETE" => "Delete",
            "UP" => "Up",
            "DOWN" => "Down",
            "LEFT" => "Left",
            "RIGHT" => "Right",
            _ => key.ToLower()
        };
    }

    private int MapKeyToWindowsVirtualKey(string key)
    {
        // Códigos de tecla virtual do Windows (simplificado)
        return key.ToUpper() switch
        {
            "CTRL" or "CONTROL" => 0x11, // VK_CONTROL
            "SHIFT" => 0x10, // VK_SHIFT
            "ALT" => 0x12, // VK_MENU
            "META" or "CMD" or "WIN" => 0x5B, // VK_LWIN
            "ENTER" => 0x0D, // VK_RETURN
            "SPACE" => 0x20, // VK_SPACE
            "TAB" => 0x09, // VK_TAB
            "ESC" or "ESCAPE" => 0x1B, // VK_ESCAPE
            "BACKSPACE" => 0x08, // VK_BACK
            "DELETE" => 0x2E, // VK_DELETE
            "UP" => 0x26, // VK_UP
            "DOWN" => 0x28, // VK_DOWN
            "LEFT" => 0x25, // VK_LEFT
            "RIGHT" => 0x27, // VK_RIGHT
            _ => 0
        };
    }

    private string MapKeyToMacOS(string key)
    {
        return key.ToUpper() switch
        {
            "CTRL" or "CONTROL" => "control",
            "SHIFT" => "shift",
            "ALT" => "option",
            "META" or "CMD" or "WIN" => "command",
            "ENTER" => "return",
            "SPACE" => "space",
            "TAB" => "tab",
            "ESC" or "ESCAPE" => "escape",
            "BACKSPACE" => "delete",
            "DELETE" => "forward delete",
            "UP" => "up arrow",
            "DOWN" => "down arrow",
            "LEFT" => "left arrow",
            "RIGHT" => "right arrow",
            _ => key.ToLower()
        };
    }
}

