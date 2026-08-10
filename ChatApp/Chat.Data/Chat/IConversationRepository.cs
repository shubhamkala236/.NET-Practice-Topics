using System;
using System.Collections.Generic;
using System.Text;

namespace Chat.Data.Chat
{
	public interface IConversationRepository
	{
		Task<Conversation> CreateAsync(string userId, string title, CancellationToken ct = default);

		Task<List<Conversation>> ListForUserAsync(string userId, CancellationToken ct = default);

		// Returns null if the conversation doesn't exist OR belongs to a different user.
		// Callers must treat null the same way regardless of which case it was —
		// never leak whether a conversation exists to a user who doesn't own it.
		Task<Conversation?> GetForUserAsync(Guid conversationId, string userId, CancellationToken ct = default);

		Task<List<Message>> GetMessagesAsync(Guid conversationId, CancellationToken ct = default);
	}
}
