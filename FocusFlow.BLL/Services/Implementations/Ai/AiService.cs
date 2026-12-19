using System.Text;
using System.Text.Json;
using FocusFlow.BLL.Localization;

namespace FocusFlow.BLL.Services.Implementations.Ai;

public sealed class AiService : IAiService
{
    private readonly HttpClient _http;
    private readonly IAiQuotaService _quota;
    private readonly AiOptions _options;
    private readonly ILogger<AiService> _logger;

    public AiService(
        HttpClient http,
        IAiQuotaService quota,
        IOptions<AiOptions> options,
        ILogger<AiService> logger)
    {
        _http = http;
        _http.Timeout = TimeSpan.FromSeconds(Math.Clamp(options.Value.TimeoutSeconds, 5, 60));
        _quota = quota;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<string?> AskAsync(string systemPrompt, string userPrompt, CancellationToken cancellationToken = default, bool matchUserLanguage = false)
    {
        if (!_options.Enabled || string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            return null;
        }

        var models = SelectModels();
        if (models.Count == 0)
        {
            _logger.LogWarning("No AI model is configured.");
            return null;
        }

        var attempted = false;
        foreach (var model in models)
        {
            if (!_quota.TryConsumeModel(model, _options.DailyQuotaPerModel, out _))
            {
                _logger.LogWarning("AI model {Model} daily limit reached; trying the next model.", model);
                continue;
            }

            attempted = true;
            var content = await TryModelAsync(model, systemPrompt, userPrompt, matchUserLanguage, cancellationToken);
            if (!string.IsNullOrWhiteSpace(content))
            {
                return content;
            }
        }

        if (!attempted)
        {
            throw new AiQuotaExceededException();
        }

        return null;
    }

    private List<string> SelectModels()
    {
        var models = new List<string>();
        AddModel(models, _options.Model);
        foreach (var fallback in _options.FallbackModels ?? [])
        {
            AddModel(models, fallback);
        }

        return models;
    }

    private static void AddModel(List<string> models, string? model)
    {
        var value = (model ?? string.Empty).Trim();
        if (value.Length > 0 && !models.Contains(value, StringComparer.OrdinalIgnoreCase))
        {
            models.Add(value);
        }
    }

    private async Task<string?> TryModelAsync(string model, string systemPrompt, string userPrompt, bool matchUserLanguage, CancellationToken cancellationToken)
    {
        try
        {
            var baseUrl = _options.BaseUrl.EndsWith('/') ? _options.BaseUrl : _options.BaseUrl + "/";
            var payload = new Dictionary<string, object?>
            {
                ["model"] = model,
                ["messages"] = new[]
                {
                    new Dictionary<string, string> { ["role"] = "system", ["content"] = matchUserLanguage ? systemPrompt : WithLanguage(systemPrompt) },
                    new Dictionary<string, string> { ["role"] = "user", ["content"] = userPrompt }
                },
                ["temperature"] = 0.4,
                ["max_tokens"] = _options.MaxOutputTokens
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, baseUrl + "chat/completions")
            {
                Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
            };
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _options.ApiKey);

            using var response = await _http.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("AI model {Model} failed with status code {StatusCode}; trying the next model.", model, (int)response.StatusCode);
                return null;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            return ReadContent(document.RootElement);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "AI model {Model} request failed; trying the next model.", model);
            return null;
        }
    }

    private static string WithLanguage(string systemPrompt)
        => CultureText.IsArabic
            ? systemPrompt + "\n\nAlways write every user-facing string in Arabic (العربية). Translate task titles, file names, names and other data when needed. Never reply in English."
            : systemPrompt + "\n\nAlways write every user-facing string in English.";

    private static string? ReadContent(JsonElement root)
    {
        if (!root.TryGetProperty("choices", out var choices) || choices.ValueKind != JsonValueKind.Array || choices.GetArrayLength() == 0)
        {
            return null;
        }

        var first = choices[0];
        if (!first.TryGetProperty("message", out var message))
        {
            return null;
        }

        return message.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.String
            ? content.GetString()
            : null;
    }
}
