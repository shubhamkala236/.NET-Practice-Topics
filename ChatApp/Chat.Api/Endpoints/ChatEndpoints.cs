using System.Security.Claims;
using System.Text.Json;
using Chat.Agents;
using Chat.Data.Chat;
using Microsoft.Agents.AI;
using Microsoft.EntityFrameworkCore;

namespace Chat.Api.Endpoints;

public static class ChatEndpoints
{
	public record SendMessageRequest(string Message);

		public static void MapChatEndpoints(this WebApplication app)
		{
			var group = app.MapGroup("/api/conversations").RequireAuthorization();

			group.MapPost("/{id:guid}/messages", PostMessages);
		}

		private static async Task<IResult> PostMessages(
			Guid id,
			SendMessageRequest request,
			AIAgent agent,
			IConversationRepository repo,
			ChatDbContext db,
			ClaimsPrincipal user,
			CancellationToken ct)
		{
			if (string.IsNullOrWhiteSpace(request.Message))
				return Results.BadRequest(new { error = "Message cannot be empty." });

			// Ownership boundary: not yours -> it does not exist.
			var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
			var conversation = await repo.GetForUserAsync(id, userId, ct);
			if (conversation is null)
				return Results.NotFound();

			var previousSession = await db.SessionStates
				.FirstOrDefaultAsync(s => s.ConversationId == id, ct);

			AgentSession session;
			if (previousSession is null)
			{
				session = await agent.CreateSessionAsync(ct);
				EfChatHistoryProvider.BindConversation(session, id);
			}
			else
			{
				using var doc = JsonDocument.Parse(previousSession.StateJson);
				session = await agent.DeserializeSessionAsync(doc.RootElement, cancellationToken: ct);
			}

			var response = await agent.RunAsync(request.Message, session, cancellationToken: ct);

			// Provider already wrote the messages; we only persist session state.
			var serialized = await agent.SerializeSessionAsync(session, cancellationToken: ct);
			var now = DateTimeOffset.UtcNow;

			if (previousSession is null)
			{
				db.SessionStates.Add(new SessionState
				{
					ConversationId = id,
					StateJson = serialized.GetRawText(),
					UpdatedAt = now
				});
			}
			else
			{
				previousSession.StateJson = serialized.GetRawText();
				previousSession.UpdatedAt = now;
			}

			await db.SaveChangesAsync(ct);

			return Results.Ok(new { reply = response.Text });
		}
}