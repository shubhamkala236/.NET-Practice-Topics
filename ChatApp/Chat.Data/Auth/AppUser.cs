using Microsoft.AspNetCore.Identity;

namespace Chat.Data.Auth
{
	public class AppUser : IdentityUser
	{
		public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
	}
}
