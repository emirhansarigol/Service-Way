using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Application.Interfaces;
using Microsoft.Extensions.Configuration;

namespace Infrastructure.Services;

public class ArtVoiceService : IArtVoiceService
{
    private readonly HttpClient _httpClient;
    private readonly string _baseUrl;
    private readonly string _apiKey;

    public ArtVoiceService(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _baseUrl = (configuration["ArtVoice:BaseUrl"] ?? "http://localhost:8000").TrimEnd('/');
        _apiKey = configuration["ArtVoice:InternalApiKey"] ?? "RepairSystem_ArtVoice_Gizli_Anahtar_2026";
    }

    public async Task<ArtVoiceInitResponse?> InitChatAsync(
        string trackingCode,
        string mechanicEmail,
        string mechanicFirstName,
        string mechanicLastName)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{_baseUrl}/api/v1/internal/repair-chat/init");
        request.Headers.Add("X-Internal-Api-Key", _apiKey);
        request.Content = JsonContent.Create(new
        {
            tracking_code = trackingCode,
            mechanic_email = mechanicEmail,
            mechanic_first_name = mechanicFirstName,
            mechanic_last_name = mechanicLastName
        });

        var response = await _httpClient.SendAsync(request);
        if (!response.IsSuccessStatusCode) return null;

        return await response.Content.ReadFromJsonAsync<ArtVoiceInitResponse>();
    }

    public async Task<string?> GetTokenAsync(string artVoiceUserId)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{_baseUrl}/api/v1/internal/repair-chat/token");
        request.Headers.Add("X-Internal-Api-Key", _apiKey);
        request.Content = JsonContent.Create(new { user_id = artVoiceUserId });

        var response = await _httpClient.SendAsync(request);
        if (!response.IsSuccessStatusCode) return null;

        var data = await response.Content.ReadFromJsonAsync<TokenResponse>();
        return data?.AccessToken;
    }

    public async Task<bool> CloseChatAsync(string channelId, string guestUserId)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{_baseUrl}/api/v1/internal/repair-chat/close");
        request.Headers.Add("X-Internal-Api-Key", _apiKey);
        request.Content = JsonContent.Create(new
        {
            channel_id = channelId,
            guest_user_id = guestUserId
        });

        var response = await _httpClient.SendAsync(request);
        return response.IsSuccessStatusCode;
    }

    private class TokenResponse
    {
        [JsonPropertyName("access_token")]
        public string AccessToken { get; set; } = string.Empty;
    }
}