using Microsoft.JSInterop;

namespace StudyMyWay.Components.Pages.Service
{
    // Plays a short chime and flashes the browser tab title when a timer finishes.
    // The JavaScript lives in wwwroot/js/timer-alert.js and is loaded only when first needed.
    public sealed class TimerAlertService : IAsyncDisposable
    {
        private readonly IJSRuntime _js;
        private IJSObjectReference? _module;

        public TimerAlertService(IJSRuntime js) => _js = js;

        public async Task AlertAsync(string timerTitle)
        {
            try
            {
                _module ??= await _js.InvokeAsync<IJSObjectReference>("import", "./js/timer-alert.js");
                // The tab title is passed in the user's language.
                await _module.InvokeVoidAsync("alertTimeUp", SharedResource.Get("Time's up: {0}", timerTitle));
            }
            catch (Exception)
            {
                // Sound/title flash is a nice-to-have; the on-screen "Time's up!" still shows.
            }
        }

        public async Task StopFlashAsync()
        {
            try
            {
                if (_module is not null)
                    await _module.InvokeVoidAsync("stopFlash");
            }
            catch (Exception)
            {
            }
        }

        public async ValueTask DisposeAsync()
        {
            try
            {
                if (_module is not null)
                    await _module.DisposeAsync();
            }
            catch (Exception)
            {
            }
        }
    }
}
