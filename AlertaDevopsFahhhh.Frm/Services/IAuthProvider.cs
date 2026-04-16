using System.IO;
using System.Net.Http.Headers;
using Microsoft.Identity.Client;
using Microsoft.Identity.Client.Extensions.Msal;

namespace AlertaDevopsFahhhh.Frm.Services;

public interface IAuthProvider
{
    Task<AuthenticationHeaderValue> GetAuthHeaderAsync();
    string DisplayName { get; }
}

public class InteractiveAuthProvider : IAuthProvider
{
    // Azure CLI public client id — pre-consented for Azure DevOps.
    private const string ClientId = "04b07795-8ddb-461a-bbee-02f9e1bf7b46";
    private const string Authority = "https://login.microsoftonline.com/organizations";
    private static readonly string[] Scopes = { "499b84ac-1321-427f-aa17-267ca6975798/.default" };

    private IPublicClientApplication? _app;
    private IAccount? _account;
    private MsalCacheHelper? _cacheHelper;

    public bool IsSignedIn => _account != null;
    public string DisplayName => _account?.Username ?? "(não autenticado)";

    private async Task<IPublicClientApplication> GetAppAsync()
    {
        if (_app != null) return _app;

        _app = PublicClientApplicationBuilder.Create(ClientId)
            .WithAuthority(Authority)
            .WithRedirectUri("http://localhost")
            .Build();

        try
        {
            var cacheDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "AlertaDevopsFahhhh");
            Directory.CreateDirectory(cacheDir);
            var storage = new StorageCreationPropertiesBuilder("msal.cache", cacheDir).Build();
            _cacheHelper = await MsalCacheHelper.CreateAsync(storage);
            _cacheHelper.RegisterCache(_app.UserTokenCache);
        }
        catch
        {
            // fallback: in-memory cache; still works for the current session
        }

        var accounts = await _app.GetAccountsAsync();
        _account = accounts.FirstOrDefault();
        return _app;
    }

    public async Task TryRestoreSessionAsync()
    {
        var app = await GetAppAsync();
        var accounts = await app.GetAccountsAsync();
        _account = accounts.FirstOrDefault();
    }

    public async Task SignInInteractiveAsync(IntPtr parentWindow)
    {
        var app = await GetAppAsync();
        var result = await app.AcquireTokenInteractive(Scopes)
            .WithParentActivityOrWindow(parentWindow)
            .WithPrompt(Prompt.SelectAccount)
            .ExecuteAsync();
        _account = result.Account;
    }

    public async Task SignOutAsync()
    {
        var app = await GetAppAsync();
        var accounts = await app.GetAccountsAsync();
        foreach (var a in accounts) await app.RemoveAsync(a);
        _account = null;
    }

    public async Task<AuthenticationHeaderValue> GetAuthHeaderAsync()
    {
        var app = await GetAppAsync();
        if (_account == null)
            throw new InvalidOperationException("Não autenticado. Clique em Login primeiro.");
        try
        {
            var result = await app.AcquireTokenSilent(Scopes, _account).ExecuteAsync();
            return new AuthenticationHeaderValue("Bearer", result.AccessToken);
        }
        catch (MsalUiRequiredException)
        {
            throw new InvalidOperationException("Sessão expirou. Clique em Login novamente.");
        }
    }
}
