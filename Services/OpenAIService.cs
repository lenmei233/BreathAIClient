using BreathAIClient.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace BreathAIClient.Services
{
    public class ModelListResponse
    {
        [JsonPropertyName("data")]
        public List<ModelItem> Data { get; set; } = new();
    }

    public class ModelItem
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = "";
    }

    public class OpenAIService
    {
        private readonly HttpClient _httpClient;

        public OpenAIService()
        {
            _httpClient = new HttpClient();
            _httpClient.Timeout = TimeSpan.FromMinutes(5);
        }

        // 辅助方法：拼接 URL
        private string GetChatEndpoint(string baseUrl)
        {
            var url = baseUrl.TrimEnd('/');
            if (!url.EndsWith("/v1")) url += "/v1"; // 简单容错
            return $"{url}/chat/completions";
        }

        private string GetModelsEndpoint(string baseUrl)
        {
            var url = baseUrl.TrimEnd('/');
            if (!url.EndsWith("/v1")) url += "/v1";
            return $"{url}/models";
        }

        // 获取模型列表
        public async Task<List<string>> GetModelsAsync(string baseUrl, string apiKey)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, GetModelsEndpoint(baseUrl));
            if (!string.IsNullOrEmpty(apiKey))
            {
                request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);
            }

            var response = await _httpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<ModelListResponse>(json);

            var list = new List<string>();
            if (result?.Data != null)
            {
                foreach (var item in result.Data) list.Add(item.Id);
            }
            return list;
        }

        // 流式对话（参数动态化）
        public async IAsyncEnumerable<string> StreamChatAsync(
            string baseUrl, string apiKey, string model,
            List<ChatMessage> history, CancellationToken ct)
        {
            var requestBody = new ChatRequest
            {
                Model = model,
                Messages = history,
                Stream = true
            };

            var request = new HttpRequestMessage(HttpMethod.Post, GetChatEndpoint(baseUrl));
            if (!string.IsNullOrEmpty(apiKey))
            {
                request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);
            }
            request.Content = JsonContent.Create(requestBody);

            using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync(ct);
                throw new Exception($"API Error: {response.StatusCode} - {error}");
            }

            using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var reader = new StreamReader(stream);

            while (!reader.EndOfStream && !ct.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync(ct);
                if (string.IsNullOrWhiteSpace(line)) continue;
                line = line.Trim();

                if (line.StartsWith("data: "))
                {
                    var data = line.Substring(6);
                    if (data == "[DONE]") break;

                    ChatCompletionChunk? chunk = null;
                    try { chunk = JsonSerializer.Deserialize<ChatCompletionChunk>(data); } catch { }

                    var text = chunk?.Choices?[0]?.Delta?.Content;
                    if (!string.IsNullOrEmpty(text)) yield return text;
                }
            }
        }
    }
}