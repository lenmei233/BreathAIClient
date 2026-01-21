using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace BreathAIClient.Models
{
    // 聊天消息实体
    public class ChatMessage
    {
        [JsonPropertyName("role")]
        public string Role { get; set; } = "user"; // "user" or "assistant" or "system"

        [JsonPropertyName("content")]
        public string Content { get; set; } = string.Empty;
    }

    // 请求体
    public class ChatRequest
    {
        [JsonPropertyName("model")]
        public string Model { get; set; } = "deepseek-v3.2";

        [JsonPropertyName("messages")]
        public List<ChatMessage> Messages { get; set; } = new();

        [JsonPropertyName("stream")]
        public bool Stream { get; set; } = true;
    }

    // 流式响应块结构
    public class ChatCompletionChunk
    {
        [JsonPropertyName("choices")]
        public List<ChatCompletionChoice> Choices { get; set; } = new();
    }

    public class ChatCompletionChoice
    {
        [JsonPropertyName("delta")]
        public ChatMessage Delta { get; set; } = new();

        [JsonPropertyName("finish_reason")]
        public string? FinishReason { get; set; }
    }
}
