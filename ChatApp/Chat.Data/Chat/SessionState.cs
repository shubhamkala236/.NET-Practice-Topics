using System;
using System.Collections.Generic;
using System.Text;

namespace Chat.Data.Chat
{
	// Holds the agent's serialized session state, keyed 1:1 to a Conversation.
	// This is what Phase 6's ChatMessageStore reads/writes on each turn.
	public class SessionState
	{
		public required Guid ConversationId { get; set; }
		public required string StateJson { get; set; }
		public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
	}
}
