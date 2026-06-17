using System;
using System.Diagnostics;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Management;
using System.Threading.Tasks;

class GtaViWatcher
{
    private const string SearchText = "Grand Theft Auto VI Trailer 3";
    private const string Url = "https://www.youtube.com/@RockstarGames/videos";
    private const int IntervalSeconds = 5;

    static async Task Main()
    {
        using var handler = new HttpClientHandler
        {
            AutomaticDecompression = System.Net.DecompressionMethods.GZip
                                   | System.Net.DecompressionMethods.Deflate
        };
        using var client = new HttpClient(handler);
        client.DefaultRequestHeaders.UserAgent.ParseAdd(
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) " +
            "AppleWebKit/537.36 (KHTML, like Gecko) " +
            "Chrome/124.0.0.0 Safari/537.36");
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en-US,en;q=0.9");
        client.Timeout = TimeSpan.FromSeconds(15);

        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Watcher baslatildi. Aranan: \"{SearchText}\"");
        Console.WriteLine($"Her {IntervalSeconds} saniyede bir {Url} kontrol ediliyor...");
        Console.WriteLine("Cikmak icin Ctrl+C\n");

        int attempt = 0;
        while (true)
        {
            attempt++;
            try
            {
                string html = await client.GetStringAsync(Url);
                int idx = html.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase);

                if (idx >= 0)
                {
                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] BULUNDU!");

                    string? videoId = ExtractNearestVideoId(html, idx);
                    if (videoId != null)
                    {
                        string videoUrl = $"https://www.youtube.com/watch?v={videoId}";
                        Console.WriteLine($"Video aciliyor: {videoUrl}");
                        OpenInBrowser(videoUrl);
                    }
                    else
                    {
                        Console.WriteLine("Video ID bulunamadi, kanal sayfasi aciliyor...");
                        OpenInBrowser(Url);
                    }

                    PlayAlertFor5Seconds();

                    Console.WriteLine("Program kapatiliyor...");
                    CloseConsoleWindow();
                    Environment.Exit(0); // Konsolu da kapat
                }
                else
                {
                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Deneme #{attempt}: henuz yok.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Hata: {ex.Message}");
            }

            await Task.Delay(IntervalSeconds * 1000);
        }
    }

    /// <summary>
    /// YouTube HTML'inde baslik metninin etrafindaki en yakin videoId'yi bulur.
    /// </summary>
    static string? ExtractNearestVideoId(string html, int titleIndex)
    {
        var regex = new Regex("\"videoId\":\"([A-Za-z0-9_-]{11})\"");

        string before = html.Substring(0, titleIndex);
        var matches = regex.Matches(before);
        if (matches.Count > 0)
        {
            return matches[matches.Count - 1].Groups[1].Value;
        }

        string after = html.Substring(titleIndex);
        var nextMatch = regex.Match(after);
        if (nextMatch.Success)
        {
            return nextMatch.Groups[1].Value;
        }

        return null;
    }

    static void OpenInBrowser(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Tarayici acilamadi: {ex.Message}");
            Console.WriteLine($"Linki manuel acabilirsin: {url}");
        }
    }

    /// <summary>
    /// Toplam ~5 saniye boyunca dikkat cekici bir ses calar.
    /// </summary>
    static void PlayAlertFor5Seconds()
    {
        Console.WriteLine("Ses caliniyor (5 saniye)...");
        try
        {
            for (int i = 0; i < 8; i++)
            {
                Console.Beep(880, 250);
                Console.Beep(1320, 250);
                Thread.Sleep(150);
            }
        }
        catch
        {
            for (int i = 0; i < 6; i++)
            {
                Console.Write('\a');
                Thread.Sleep(800);
            }
        }
    }
    /// <summary>
    /// Programi calistiran cmd/terminal penceresini de kapatir.
    /// </summary>
    static void CloseConsoleWindow()
    {
        try
        {
            // Once parent process'i (cmd.exe gibi) bul ve oldur
            int currentPid = Process.GetCurrentProcess().Id;
            var parent = GetParentProcess(currentPid);
            if (parent != null)
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "taskkill",
                    Arguments = $"/PID {parent.Id} /F",
                    CreateNoWindow = true,
                    UseShellExecute = false
                });
            }
        }
        catch
        {
            // Sessizce gec, Environment.Exit zaten cagirilacak
        }
    }

    static Process? GetParentProcess(int pid)
    {
        try
        {
            using var search = new System.Management.ManagementObjectSearcher(
                $"SELECT ParentProcessId FROM Win32_Process WHERE ProcessId = {pid}");
            foreach (var obj in search.Get())
            {
                int parentPid = Convert.ToInt32(obj["ParentProcessId"]);
                return Process.GetProcessById(parentPid);
            }
        }
        catch { }
        return null;
    }
}