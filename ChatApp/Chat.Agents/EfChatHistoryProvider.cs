using System.Text.Json;
using Chat.Data.Chat;
using Microsoft.Agents.AI;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;

namespace Chat.Agents
{
	public sealed class EfChatHistoryProvider : ChatHistoryProvider
	{
		private readonly IDbContextFactory<ChatDbContext> _dbFactory;
		public const string ConversationIdStateKey = "chatApp.conversationId";
		private static readonly string[] StateKeysCore = [ConversationIdStateKey];
		public override IReadOnlyList<string> StateKeys => StateKeysCore;

		public EfChatHistoryProvider(IDbContextFactory<ChatDbContext> dbFactory)
		{
			_dbFactory = dbFactory;
		}

		public static void BindConversation(AgentSession session, Guid conversationId)
		{
			session.StateBag.SetValue(ConversationIdStateKey, conversationId.ToString("D"));
		}

		private static Guid? GetConversationId(AgentSession session)
		=> session.StateBag.TryGetValue<string>(ConversationIdStateKey, out var raw)
		   && Guid.TryParse(raw, out var id)
			? id
			: null;


		protected override async ValueTask<IEnumerable<ChatMessage>> ProvideChatHistoryAsync(InvokingContext context, CancellationToken cancellationToken = default)
		{
			var conversationId = GetConversationId(context.Session);

			if (conversationId is null) return [];

			await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
			var rows = await db.Messages
				.Where(m => m.ConversationId == conversationId.Value)
				.OrderBy(m => m.Sequence)
				.Select(m => m.ContentJson)
				.ToListAsync(cancellationToken);

			var history = new List<ChatMessage>(rows.Count);
			foreach (var json in rows)
			{
				var message = JsonSerializer.Deserialize<ChatMessage>(json, AIJsonUtilities.DefaultOptions);
				if (message is not null)
					history.Add(message);
			}

			return history;
		}

		protected override async ValueTask StoreChatHistoryAsync(InvokedContext context, CancellationToken cancellationToken = default)
		{
			// A failed turn must not be persisted, or the history gets a dangling user message.
			if (context.InvokeException is not null)
				return;

			var conversationId = GetConversationId(context.Session);
			if (conversationId is null) return;

			await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);

			var lastSequence = await db.Messages
			.Where(m => m.ConversationId == conversationId.Value)
			.Select(m => (int?)m.Sequence)
			.MaxAsync(cancellationToken) ?? -1;

			var now = DateTime.UtcNow;

			foreach (var message in context.RequestMessages.Concat(context.ResponseMessages))
			{
				db.Messages.Add(new Message
				{
					ConversationId = conversationId.Value,
					Sequence = ++lastSequence,
					Role = message.Role.Value,
					ContentJson = JsonSerializer.Serialize(message, AIJsonUtilities.DefaultOptions),
					CreatedAt = now
				});
			}

			var conversation = await db.Conversations.FirstOrDefaultAsync(c => c.Id == conversationId.Value, cancellationToken);
			if (conversation is not null)
				conversation.UpdatedAt = now;

			await db.SaveChangesAsync(cancellationToken);
		}
	}
}
