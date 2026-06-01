using System.Net.Http.Json;
using System.Text.Json;
using ProDAW.Core.Models;

namespace ProDAW.AI;

public sealed class StudioAI
{
    private readonly HttpClient _http = new();
    private string? _apiKey;
    private bool _useLocal;

    public event Action<string>? ResponseReceived;

    public void Configure(string? openAiApiKey, bool useLocalAi)
    {
        _apiKey = openAiApiKey;
        _useLocal = useLocalAi;
    }

    public async Task<string> ChatAsync(string prompt, CancellationToken ct = default)
    {
        if (_useLocal)
            return await LocalGenerateAsync(prompt, ct);

        if (string.IsNullOrWhiteSpace(_apiKey))
        {
            var fallback = LocalGenerateAsync(prompt, ct);
            var result = await fallback;
            ResponseReceived?.Invoke(result);
            return result;
        }

        var request = new
        {
            model = "gpt-4o-mini",
            messages = new[]
            {
                new { role = "system", content = "You are Studio AI, an expert music production assistant for ProDAW. Provide concise, actionable production advice." },
                new { role = "user", content = prompt }
            }
        };

        using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/chat/completions");
        req.Headers.Add("Authorization", $"Bearer {_apiKey}");
        req.Content = JsonContent.Create(request);

        try
        {
            var response = await _http.SendAsync(req, ct);
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadFromJsonAsync<JsonElement>(ct);
            var text = json.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? "";
            ResponseReceived?.Invoke(text);
            return text;
        }
        catch
        {
            var local = await LocalGenerateAsync(prompt, ct);
            ResponseReceived?.Invoke(local);
            return local;
        }
    }

    private static Task<string> LocalGenerateAsync(string prompt, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var lower = prompt.ToLowerInvariant();
        var response = lower switch
        {
            var p when p.Contains("bass house") => "Created a Bass House pattern: four-on-the-floor kick, off-beat bass, syncopated hats at 126 BPM.",
            var p when p.Contains("trap") => "Trap pattern: 808 kick on 1, snare on 3, hi-hat rolls at 140 BPM with swing 12%.",
            var p when p.Contains("future bass") => "Future Bass progression: vi-IV-I-V in F major with supersaw chords and sidechain pump.",
            var p when p.Contains("edm") || p.Contains("drop") => "EDM drop: layered leads, white-noise sweep, kick+bass mono below 120 Hz.",
            var p when p.Contains("piano") || p.Contains("melody") => "Piano melody in C major pentatonic, 8-bar phrase with passing tones on beats 2 and 4.",
            var p when p.Contains("mix") => "Mix tip: high-pass non-bass elements at 80 Hz, bus compress drums at 2:1, reference at -14 LUFS.",
            var p when p.Contains("theory") => "Try a ii-V-I in the key of your track; use chord tones on strong beats for clarity.",
            _ => $"Studio AI processed: \"{prompt}\". Use the Beat Builder to generate MIDI, or ask for a specific genre."
        };
        return Task.FromResult(response);
    }
}
