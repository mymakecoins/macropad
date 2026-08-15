using System.Diagnostics;
using MacroPad.Application.Abstractions;
using MacroPad.Application.Execution;

namespace MacroPad.Infrastructure.Platform.X11;

public sealed class X11InputExecutor(IX11NativeDriver driver) : IInputExecutor
{
    public async Task<ExecutionResult> ExecuteAsync(MacroSnapshot snapshot, MacroPad.Application.Execution.ExecutionContext context, CancellationToken ct)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            foreach (var action in snapshot.Configuration.Pages.SelectMany(x => x.Buttons).SelectMany(x => x.Actions))
            {
                ct.ThrowIfCancellationRequested();

                if (action.Type is "actions" or "command" or "script")
                {
                    throw new InvalidOperationException($"Action type '{action.Type}' is not accepted by the execution API.");
                }

                switch (action.Type.ToLowerInvariant())
                {
                    case "keyboardshortcut":
                        ExecuteShortcut(action.Value ?? string.Empty);
                        break;

                    case "text":
                        ExecuteText(action.Value ?? string.Empty);
                        break;

                    case "delay":
                        if (int.TryParse(action.Value, out var ms) && ms > 0)
                        {
                            await Task.Delay(ms, ct);
                        }
                        break;
                }
            }

            return ExecutionResult.Succeeded(stopwatch.Elapsed);
        }
        catch (OperationCanceledException)
        {
            return ExecutionResult.Failed("EXECUTION_CANCELLED", stopwatch.Elapsed);
        }
        catch (Exception)
        {
            return ExecutionResult.Failed("X11_EXECUTION_FAILED", stopwatch.Elapsed);
        }
    }

    private void ExecuteShortcut(string shortcut)
    {
        if (string.IsNullOrWhiteSpace(shortcut)) return;

        var parts = shortcut.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0) return;

        using var tracker = new ModifierTracker(driver.ReleaseKey);
        try
        {
            // Pressionar modificadores e registrar no tracker
            for (int i = 0; i < parts.Length - 1; i++)
            {
                var keysym = driver.KeysymFromKeyName(parts[i]);
                var keycode = driver.KeycodeFromKeysym(keysym);
                if (keycode > 0)
                {
                    driver.PressKey(keycode);
                    tracker.RecordPress(keycode);
                }
            }

            // Pressionar e soltar tecla principal
            var mainKey = parts[^1];
            var mainKeysym = driver.KeysymFromKeyName(mainKey);
            var mainKeycode = driver.KeycodeFromKeysym(mainKeysym);
            if (mainKeycode > 0)
            {
                driver.PressKey(mainKeycode);
                driver.ReleaseKey(mainKeycode);
            }

            driver.Flush();
        }
        finally
        {
            // Liberação estritamente garantida dos modificadores
            tracker.ReleaseAll(driver.ReleaseKey);
            driver.Flush();
        }
    }

    private void ExecuteText(string text)
    {
        if (string.IsNullOrEmpty(text)) return;

        foreach (var ch in text)
        {
            var keysym = driver.KeysymFromKeyName(ch.ToString());
            var keycode = driver.KeycodeFromKeysym(keysym);
            if (keycode > 0)
            {
                driver.PressKey(keycode);
                driver.ReleaseKey(keycode);
            }
        }

        driver.Flush();
    }
}
