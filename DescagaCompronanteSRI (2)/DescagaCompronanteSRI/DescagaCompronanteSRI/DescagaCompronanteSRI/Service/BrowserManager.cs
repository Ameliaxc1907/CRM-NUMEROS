using Microsoft.Playwright;

public sealed class BrowserManager : IAsyncDisposable
{
    private readonly SemaphoreSlim _initializationLock = new(1, 1);
    private IPlaywright? _playwright;
    private IBrowser? _browser;
    private bool _disposed;

    public async Task<IBrowserContext> CreateContextAsync(
        BrowserNewContextOptions options,
        CancellationToken cancellationToken = default)
    {
        var browser = await GetBrowserAsync(cancellationToken);

        try
        {
            return await CreateContextAsync(browser, options, cancellationToken);
        }
        catch (PlaywrightException) when (!browser.IsConnected)
        {
            await InvalidateDisconnectedBrowserAsync(browser, cancellationToken);
            browser = await GetBrowserAsync(cancellationToken);
            return await CreateContextAsync(browser, options, cancellationToken);
        }
    }

    private async Task<IBrowserContext> CreateContextAsync(
        IBrowser browser,
        BrowserNewContextOptions options,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var context = await browser.NewContextAsync(options);

        if (cancellationToken.IsCancellationRequested)
        {
            await context.CloseAsync();
            cancellationToken.ThrowIfCancellationRequested();
        }

        return context;
    }

    private async Task<IBrowser> GetBrowserAsync(CancellationToken cancellationToken)
    {
        if (_browser is { IsConnected: true })
            return _browser;

        await _initializationLock.WaitAsync(cancellationToken);
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (_browser is { IsConnected: true })
                return _browser;

            _browser = null;
            _playwright?.Dispose();
            _playwright = await Playwright.CreateAsync();

            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
                {
                    Headless = true,
                    Channel = "chrome",
                    Args = new[]
                    {
                        "--no-sandbox", "--disable-setuid-sandbox",
                        "--disable-blink-features=AutomationControlled",
                        "--disable-dev-shm-usage", "--window-size=1920,1080",
                        "--disable-gpu-sandbox", "--use-gl=swiftshader", "--enable-webgl",
                        "--hide-scrollbars", "--mute-audio", "--use-fake-ui-for-media-stream",
                        "--disable-features=IsolateOrigins,site-per-process"
                    }
                });
                return _browser;
            }
            catch
            {
                _playwright.Dispose();
                _playwright = null;
                throw;
            }
        }
        finally
        {
            _initializationLock.Release();
        }
    }

    private async Task InvalidateDisconnectedBrowserAsync(
        IBrowser failedBrowser,
        CancellationToken cancellationToken)
    {
        await _initializationLock.WaitAsync(cancellationToken);
        try
        {
            if (ReferenceEquals(_browser, failedBrowser) && !failedBrowser.IsConnected)
            {
                _browser = null;
                _playwright?.Dispose();
                _playwright = null;
            }
        }
        finally
        {
            _initializationLock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _initializationLock.WaitAsync();
        try
        {
            if (_disposed)
                return;

            _disposed = true;

            if (_browser is not null)
            {
                try
                {
                    await _browser.CloseAsync();
                }
                catch (PlaywrightException)
                {
                    // El proceso del navegador ya puede estar cerrado durante el apagado.
                }
            }

            _browser = null;
            _playwright?.Dispose();
            _playwright = null;
        }
        finally
        {
            _initializationLock.Release();
            _initializationLock.Dispose();
        }
    }
}
