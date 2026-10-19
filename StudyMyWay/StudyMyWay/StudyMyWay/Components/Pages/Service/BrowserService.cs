using System.Threading.Tasks;
using Microsoft.JSInterop;

namespace StudyMyWay.Components.Pages.Service
{
    public sealed class BrowserService
    {
        private readonly IJSRuntime _js;
        public BrowserService(IJSRuntime js) => _js = js;

        public async ValueTask Open(string url,string target = "_blank", string features = "")
        {
            await _js.InvokeVoidAsync("browser.openExternal", url, target, features);
        }
    }
}
