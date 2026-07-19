using Microsoft.JSInterop;

namespace EventEase.Services;

/// <summary>Implementación de <see cref="IBrowserStorage"/> sobre window.localStorage.</summary>
public sealed class LocalStorage(IJSRuntime js) : IBrowserStorage
{
    public ValueTask<string?> GetAsync(string key) =>
        js.InvokeAsync<string?>("localStorage.getItem", key);

    public ValueTask SetAsync(string key, string value) =>
        js.InvokeVoidAsync("localStorage.setItem", key, value);

    public ValueTask RemoveAsync(string key) =>
        js.InvokeVoidAsync("localStorage.removeItem", key);
}
