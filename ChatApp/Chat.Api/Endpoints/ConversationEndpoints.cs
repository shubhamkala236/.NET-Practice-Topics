using System.Security.Claims;
using Chat.Data.Auth;
using Chat.Data.Chat;
using Microsoft.AspNetCore.Identity;

namespace Chat.Api.Endpoints
{
	public static class ConversationEndpoints
	{
		public static void MapConversationEndpoints(this WebApplication app)
		{
			var conversations = app.MapGroup("/api/conversations").RequireAuthorization();

			conversations.MapPost("/", CreateConversation);
			conversations.MapGet("/", ListConversations);
			conversations.MapGet("/{id:guid}/messages", GetMessages);
		}

		private static async Task<IResult> CreateConversation(
			CreateConversationRequest request,
			ClaimsPrincipal user,
			UserManager<AppUser> userManager,
			IConversationRepository repo)
		{
			var userId = userManager.GetUserId(user)!;
			var conversation = await repo.CreateAsync(userId, request.Title ?? "New conversation");
			return Results.Ok(conversation);
		}

		private static async Task<IResult> ListConversations(
			ClaimsPrincipal user,
			UserManager<AppUser> userManager,
			IConversationRepository repo)
		{
			var userId = userManager.GetUserId(user)!;
			var list = await repo.ListForUserAsync(userId);
			return Results.Ok(list);
		}

		private static async Task<IResult> GetMessages(
			Guid id,
			ClaimsPrincipal user,
			UserManager<AppUser> userManager,
			IConversationRepository repo)
		{
			var userId = userManager.GetUserId(user)!;
			var conversation = await repo.GetForUserAsync(id, userId);
			if (conversation is null) return Results.NotFound();

			var messages = await repo.GetMessagesAsync(id);
			return Results.Ok(messages);
		}
	}
	public record CreateConversationRequest(string? Title);
}
