
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Chat.Agents;
using Chat.Api.Endpoints;
using Chat.Data.Auth;
using Chat.Data.Chat;
using Microsoft.Agents.AI;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Scalar.AspNetCore;

namespace Chat.Api
{
	public class Program
	{
		public static async Task Main(string[] args)
		{
			var builder = WebApplication.CreateBuilder(args);

			// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
			builder.Services.AddOpenApi();

			builder.Services.AddDbContext<AuthDbContext>(options => options.UseInMemoryDatabase("AuthDb"));
			builder.Services
					.AddIdentityApiEndpoints<AppUser>(options =>
					{
						options.Password.RequiredLength = 5;
						options.User.RequireUniqueEmail = true;
					})
					.AddEntityFrameworkStores<AuthDbContext>();

			builder.Services.Configure<BearerTokenOptions>(IdentityConstants.BearerScheme, options =>
			{
				options.BearerTokenExpiration = TimeSpan.FromHours(4);
			});

			// ---- Chat store: SQLite for now. Durable, unlike AuthDb. ----
			builder.Services.AddDbContextFactory<ChatDbContext>(options => options.UseSqlite(builder.Configuration.GetConnectionString("ChatDb") ?? "Data Source=chat.db"), lifetime: ServiceLifetime.Scoped);
			builder.Services.AddScoped<IConversationRepository, ConversationRepository>();

			builder.Services.AddAuthorization();

			//Ollama API configuration
			var ollamaEndpoint = builder.Configuration["Ollama:Endpoint"] ?? "http://localhost:11434";
			var ollamaModel = builder.Configuration["Ollama:Model"] ?? "llama3.2";

			//Adding singletons for IChatClient, AIAgent, and EfChatHistoryProvider
			builder.Services.AddSingleton(sp => ChatAgentFactory.CreateOllamaChatClient(ollamaEndpoint, ollamaModel)); // IChatClient singleton instance used to create chat instance once then is reused for all subsequent AIAGENT requests
			//builder.Services.AddSingleton(sp => ChatAgentFactory.CreateAgent(sp.GetRequiredService<IChatClient>())); //old AIAGENT instance with no history
			builder.Services.AddScoped<EfChatHistoryProvider>();
			builder.Services.AddScoped<AIAgent>(sp => 
			{
				var chatClient = sp.GetRequiredService<IChatClient>();
				var historyProvider = sp.GetRequiredService<EfChatHistoryProvider>();

				return chatClient.AsAIAgent(new ChatClientAgentOptions{
					Name = "Assistant",
					ChatOptions = new ChatOptions { Instructions = "You are a helpful assistant." },
					ChatHistoryProvider = historyProvider
				});
			});

			//CORS
			builder.Services.AddCors(options =>
			{
				options.AddPolicy("AngularDevCors", policy =>
					policy.WithOrigins("http://localhost:4200")
						  .AllowAnyHeader()
						  .AllowAnyMethod());
			});

			var app = builder.Build();

			//Seed user
			await SeedUserAsync(app.Services);

			// Configure the HTTP request pipeline.
			if (app.Environment.IsDevelopment())
			{
				app.MapOpenApi();
				app.MapScalarApiReference();
			}

			//app.UseHttpsRedirection();
			app.UseCors("AngularDevCors");

			app.UseAuthentication();
			app.UseAuthorization();

			// Endpoints
			app.MapGet("/health", () => Results.Ok(new { status = "ok", time = DateTimeOffset.UtcNow })).AllowAnonymous();

			// ---- Identity endpoints: /api/auth/register, /login, /refresh, etc. ----
			app.MapGroup("/api/auth").MapIdentityApi<AppUser>();

			// ---- TEMPORARY: proves the Ollama connection works. Deleted in Phase 7. ----
			//app.MapPost("/api/dev/chat", async (DevChatRequest request, [FromServices] AIAgent agent, CancellationToken ct) =>
			//{
			//	return Results.Stream(async stream =>
			//	{

			//		try{
			//			await foreach (var update in agent
			//			.RunStreamingAsync(request.Message, cancellationToken: ct)
			//			.WithCancellation(ct))
			//			{
			//				if (string.IsNullOrEmpty(update.Text))
			//				{
			//					continue;   // tool-call and tool-result updates carry no text
			//				}

			//				await stream.WriteAsync(Encoding.UTF8.GetBytes(update.Text), ct);
			//				await stream.FlushAsync(ct);
			//			}
			//		}
			//		catch (OperationCanceledException)
			//		{
			//			// Client disconnected. Expected, not an error.
			//		}
			//		catch (Exception ex)
			//		{
			//			// Headers are already sent, so this is the only way to signal failure.
			//			await stream.WriteAsync(Encoding.UTF8.GetBytes("\n[error] stream terminated"), CancellationToken.None);
			//		}
			//	}, "text/plain; charset=utf-8");
			//}).RequireAuthorization();

			//app.MapPost("/api/dev/persist-test", async (
			//	AIAgent agent,
			//	IConversationRepository repo,
			//	ClaimsPrincipal user,
			//	CancellationToken ct) =>
			//{
			//	var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
			//	var conversation = await repo.CreateAsync(userId, "Persistence test", ct);

			//	// Turn 1 — fresh session, bound to the conversation
			//	var session1 = await agent.CreateSessionAsync(ct);
			//	EfChatHistoryProvider.BindConversation(session1, conversation.Id);
			//	var reply1 = await agent.RunAsync("My favourite colour is teal. Remember it.", session1, cancellationToken: ct);

			//	var serialized = await agent.SerializeSessionAsync(session1, cancellationToken: ct);
			//	var json = serialized.GetRawText();

			//	// Turn 2 — rebuild from serialized state only
			//	using var doc = JsonDocument.Parse(json);
			//	var session2 = await agent.DeserializeSessionAsync(doc.RootElement, cancellationToken: ct);
			//	var reply2 = await agent.RunAsync("What is my favourite colour?", session2, cancellationToken: ct);

			//	return Results.Ok(new
			//	{
			//		conversationId = conversation.Id,
			//		sessionStateJson = json,
			//		turn1 = reply1.Text,
			//		turn2 = reply2.Text
			//	});
			//}).RequireAuthorization();

			app.MapMeEndpoint();
			app.MapConversationEndpoints();
			app.MapChatEndpoints();

			app.Run();
		}
		record DevChatRequest(string Message);
		static async Task SeedUserAsync(IServiceProvider services)
		{
			using var scope = services.CreateScope();

			var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

			var existingUser = await userManager.FindByEmailAsync(email: "sk@gmail.com");

			if (existingUser == null)
			{
				var user = new AppUser
				{
					UserName = "sk@gmail.com",
					Email = "sk@gmail.com",
					EmailConfirmed = true
				};

				var result = await userManager.CreateAsync(user, "Raju1970#");

				if (!result.Succeeded)
				{
					throw new Exception(string.Join(", ", result.Errors.Select(e => e.Description)));
				}
			}
		}
	}
}
