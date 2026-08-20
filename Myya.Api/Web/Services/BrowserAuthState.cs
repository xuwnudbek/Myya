namespace Myya.Api.Web.Services;

public sealed class BrowserAuthState
{
    public string? AccessToken { get; private set; }
    public string? RefreshToken { get; private set; }
    public bool IsAuthenticated => !string.IsNullOrWhiteSpace(AccessToken);

    public event Action? OnChange;

    public void Set(string accessToken, string refreshToken)
    {
        AccessToken = accessToken;
        RefreshToken = refreshToken;
        NotifyStateChanged();
    }

    public void Clear()
    {
        AccessToken = null;
        RefreshToken = null;
        NotifyStateChanged();
    }

    private void NotifyStateChanged() => OnChange?.Invoke();
}
