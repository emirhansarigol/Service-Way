using System.Text.Json.Serialization;

namespace Application.Interfaces;

public class ArtVoiceInitResponse
{
    [JsonPropertyName("channel_id")]
    public string ChannelId { get; set; } = string.Empty;

    [JsonPropertyName("mechanic_artvoice_id")]
    public string MechanicArtVoiceId { get; set; } = string.Empty;

    [JsonPropertyName("guest_artvoice_id")]
    public string GuestArtVoiceId { get; set; } = string.Empty;
}

public interface IArtVoiceService
{
    Task<ArtVoiceInitResponse?> InitChatAsync(string trackingCode, string mechanicEmail, string mechanicFirstName, string mechanicLastName);
    Task<string?> GetTokenAsync(string artVoiceUserId);
    Task<bool> CloseChatAsync(string channelId, string guestUserId);
}