using System;
using System.Collections.Generic;
using System.Text;

namespace Chat.Data.Chat
{
	public class Message
	{
		public long Id { get; set; }
		public required Guid ConversationId { get; set; }
		public int Sequence { get; set; }
		public required string Role { get; set; }       // "user" | "assistant" | "system"
		public required string ContentJson { get; set; } // serialized ChatMessage content
		public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
	}
}
