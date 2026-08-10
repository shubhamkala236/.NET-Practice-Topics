using System.Security.Claims;
using Chat.Data.Auth;
using Microsoft.AspNetCore.Identity;

namespace Chat.Api.Endpoints
{
	public static class MeEndpoint
	{
		public static void MapMeEndpoint(this WebApplication app)
		{
			app.MapGet("/api/me", (ClaimsPrincipal user, UserManager<AppUser> userManager) =>
			{
				var userId = userManager.GetUserId(user);
				var email = user.FindFirstValue(ClaimTypes.Email);
				return Results.Ok(new { id = userId, email });
			}).RequireAuthorization();
		}
	}
}
