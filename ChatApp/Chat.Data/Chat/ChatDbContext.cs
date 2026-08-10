using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace Chat.Data.Chat
{
	public class ChatDbContext(DbContextOptions<ChatDbContext> options) : DbContext(options)
	{
		public DbSet<Conversation> Conversations => Set<Conversation>();
		public DbSet<Message> Messages => Set<Message>();
		public DbSet<SessionState> SessionStates => Set<SessionState>();

		protected override void OnModelCreating(ModelBuilder modelBuilder)
		{
			modelBuilder.Entity<Conversation>(e =>
			{
				e.HasKey(c => c.Id);
				e.Property(c => c.RowVersion).IsRowVersion();
				e.HasIndex(c => c.UserId);
			});

			modelBuilder.Entity<Message>(e =>
			{
				e.HasKey(m => m.Id);
				e.HasIndex(m => new { m.ConversationId, m.Sequence });
			});

			modelBuilder.Entity<SessionState>(e =>
			{
				e.HasKey(s => s.ConversationId);
			});
		}
	}
}
