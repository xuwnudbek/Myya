namespace Myya.Api.Configurations;

public sealed class EncryptionSettings
{
    public string AesKey { get; set; } = null!;
    public string AesIv { get; set; } = null!;
}
