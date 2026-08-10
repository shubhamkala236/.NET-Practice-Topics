using System;
using System.Collections.Generic;
using System.Text;

namespace Chat.Data.Chat
{
	public class Conversation
	{
		public Guid Id { get; set; } = Guid.NewGuid();
		public required string UserId { get; set; }
		public string Title { get; set; } = "New conversation";
		public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
		public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

		// Optimistic concurrency — added now so it's not a retrofit later.
		public byte[]? RowVersion { get; set; }
	}
}
