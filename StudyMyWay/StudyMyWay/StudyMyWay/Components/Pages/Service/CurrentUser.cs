using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace StudyMyWay.Components.Pages.Service
{
    // Who is signed in, for the services that keep each user's data separate.
    public sealed class CurrentUser
    {
        private readonly AuthenticationStateProvider _auth;
        private readonly IHttpContextAccessor _http;

        public CurrentUser(AuthenticationStateProvider auth, IHttpContextAccessor http)
        {
            _auth = auth;
            _http = http;
        }

        // The signed-in user's id, or null when nobody is signed in.
        public async Task<string?> GetIdAsync()
        {
            ClaimsPrincipal? user;
            try
            {
                // Pages (static and interactive) get the user from Blazor.
                user = (await _auth.GetAuthenticationStateAsync()).User;
            }
            catch (InvalidOperationException)
            {
                // Plain endpoints like /files/{id} aren't Blazor pages; use the request instead.
                user = _http.HttpContext?.User;
            }
            return user?.Identity?.IsAuthenticated == true
                ? user.FindFirstValue(ClaimTypes.NameIdentifier)
                : null;
        }

        // For saving and deleting: these must never run without a signed-in user.
        public async Task<string> RequireIdAsync() =>
            await GetIdAsync() ?? throw new UnauthorizedAccessException("Please log in again.");
    }
}
