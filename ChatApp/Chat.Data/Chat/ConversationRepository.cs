using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace Chat.Data.Chat
{
	public class ConversationRepository(ChatDbContext db) : IConversationRepository
	{
		public async Task<Conversation> CreateAsync(string userId, string title, CancellationToken ct = default)
		{
			var conversation = new Conversation { UserId = userId, Title = title };
			db.Conversations.Add(conversation);
			await db.SaveChangesAsync(ct);
			return conversation;
		}

		public Task<List<Conversation>> ListForUserAsync(string userId, CancellationToken ct = default) =>
			db.Conversations.AsNoTracking()
			  .Where(c => c.UserId == userId)
			  .OrderByDescending(c => c.UpdatedAt)
			  .ToListAsync(ct);

		public Task<Conversation?> GetForUserAsync(Guid conversationId, string userId, CancellationToken ct = default) =>
			db.Conversations.AsNoTracking()
			  .FirstOrDefaultAsync(c => c.Id == conversationId && c.UserId == userId, ct);

		public Task<List<Message>> GetMessagesAsync(Guid conversationId, CancellationToken ct = default) =>
			db.Messages.AsNoTracking()
			  .Where(m => m.ConversationId == conversationId)
			  .OrderBy(m => m.Sequence)
			  .ToListAsync(ct);
	}
}
