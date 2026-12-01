using System.Diagnostics;
using BotCripto.Models;

namespace BotCripto.Services;

public class NotificationService
{
    private readonly string _logDirectory;

    public NotificationService()
    {
        _logDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
        Directory.CreateDirectory(_logDirectory);
    }

    public async Task SendNotificationAsync(AnalysisResult result)
    {
        var message = FormatNotification(result);

        LogToFile(message);
        ConsoleNotification(result);

        try
        {
            await SendWindowsNotificationAsync(result);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Errore nella notifica Windows: {ex.Message}");
        }
    }

    private void LogToFile(string message)
    {
        try
        {
            var logFile = Path.Combine(_logDirectory, $"signals_{DateTime.Now:yyyy-MM-dd}.log");
            File.AppendAllText(logFile, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - {message}\n");
        }
        catch { }
    }

    private void ConsoleNotification(AnalysisResult result)
    {
        Console.WriteLine("\n" + new string('=', 60));
        Console.ForegroundColor = result.Signal.Contains("BUY") ? ConsoleColor.Green : ConsoleColor.Red;
        Console.WriteLine($"📊 SEGNALE: {result.Signal}");
        Console.ResetColor();
        Console.WriteLine($"   Crypto: {result.Symbol}");
        Console.WriteLine($"   Prezzo: ${result.CurrentPrice:F8}");
        Console.WriteLine($"   Strategia: {result.StrategyName}");
        Console.WriteLine($"   Ora: {result.AnalysisTime:yyyy-MM-dd HH:mm:ss}");

        foreach (var indicator in result.Indicators)
        {
            Console.WriteLine($"   {indicator.Key}: {indicator.Value:F4}");
        }

        Console.WriteLine(new string('=', 60) + "\n");

        Console.Beep(800, 500);
    }

    private async Task SendWindowsNotificationAsync(AnalysisResult result)
    {
        try
        {
            var title = result.Signal.Contains("BUY") ? "🚀 SEGNALE DI ACQUISTO" : "⛔ SEGNALE DI VENDITA";
            var message = $"{result.Symbol} - {result.Signal}\nPrezzo: ${result.CurrentPrice:F2}";

            var psScript = $@"
Add-Type -AssemblyName Windows.UI

$app = 'BotCripto'
[Windows.UI.Notifications.ToastNotificationManager, Windows.UI.Notifications.ToastNotificationManager]> $null
[Windows.UI.Notifications.ToastNotification, Windows.UI.Notifications.ToastNotification] > $null

$APP_ID = 'BotCripto'

$template = @""
<toast>
    <visual>
        <binding template='ToastText02'>
            <text id='1'>{title}</text>
            <text id='2'>{message}</text>
        </binding>
    </visual>
</toast>
""@

[xml]$xml = $template
$toast = New-Object Windows.UI.Notifications.ToastNotification $xml
[Windows.UI.Notifications.ToastNotificationManager]::CreateToastNotifier($APP_ID).Show($toast);
";

            var psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -Command \"{psScript.Replace("\"", "\\\"")}\"",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            };

            using (var process = Process.Start(psi))
            {
                await Task.Run(() => process?.WaitForExit());
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Errore nella notifica Windows: {ex.Message}");
        }
    }

    public async Task SendClosedTradeNotificationAsync(string symbol, decimal entryPrice, decimal exitPrice, decimal profit, decimal profitPercentage)
    {
        var profitEmoji = profit >= 0 ? "✅" : "❌";
        var title = profit >= 0 ? "🎉 PROFITTO!" : "📉 PERDITA";
        var message = $"{profitEmoji} {symbol}\nEntrata: ${entryPrice:F2} → Uscita: ${exitPrice:F2}\nP&L: {profitPercentage:F2}%";

        try
        {
            await SendWindowsDesktopNotificationAsync(title, message);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Errore nella notifica di chiusura: {ex.Message}");
        }
    }

    private async Task SendWindowsDesktopNotificationAsync(string title, string message)
    {
        try
        {
            var psScript = $@"
Add-Type -AssemblyName Windows.UI

$APP_ID = 'BotCripto'

$template = @""
<toast>
    <visual>
        <binding template='ToastText02'>
            <text id='1'>{title}</text>
            <text id='2'>{message}</text>
        </binding>
    </visual>
</toast>
""@

[xml]$xml = $template
$toast = New-Object Windows.UI.Notifications.ToastNotification $xml
[Windows.UI.Notifications.ToastNotificationManager]::CreateToastNotifier($APP_ID).Show($toast);
";

            var psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -Command \"{psScript.Replace("\"", "\\\"")}\"",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            };

            using (var process = Process.Start(psi))
            {
                await Task.Run(() => process?.WaitForExit());
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Errore nella notifica desktop: {ex.Message}");
        }
    }

    private string FormatNotification(AnalysisResult result)
    {
        return $"[{result.StrategyName}] {result.Symbol}: {result.Signal} @ ${result.CurrentPrice:F8}";
    }
}
