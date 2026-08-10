using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace MAF_Console_4_Context_Providers
{
	internal class Program
	{
		static async Task Main(string[] args)
		{
			//Chat Client Config
			var chatClient = new OllamaChatClient(
				new Uri("http://localhost:11434"),
				modelId: "llama3.2");

			//Chat Agent with instructions
			AIAgent agent = new ChatClientAgent(chatClient,
				instructions: "You are a helpful chat assistant."
				);

			//Sessions
			AgentSession session = await agent.CreateSessionAsync();

			var first = await agent.RunAsync("My name is Alice.", session);
			var second = await agent.RunAsync("What is my name?", session);

			var provider = agent.GetService<InMemoryChatHistoryProvider>();
			List<ChatMessage>? messages = provider?.GetMessages(session);
			foreach (var message in messages ?? [])
			{
				Console.WriteLine($"{message.Role}: {message.Text}");
			}

		}

		//internal sealed class SimpleServiceMemoryProvider : AIContextProvider
		//{
		//	private readonly ProviderSessionState<State> _sessionState;
		//	private readonly ServiceClient _client;

		//	public SimpleServiceMemoryProvider(ServiceClient client, Func<AgentSession?, State>? stateInitializer = null) : base(null, null)
		//	{
		//		this._sessionState = new ProviderSessionState<State>(stateInitializer ?? (_ => new State()), this.GetType().Name);
		//		this._client = client;
		//	}

		//	public override string StateKey => this._sessionState.StateKey;

		//	protected override ValueTask<AIContext> ProvideAIContextAsync(InvokingContext context, CancellationToken cancellationToken = default)
		//	{
		//		var state = this._sessionState.GetOrInitializeState(context.Session);

		//		if (state.MemoriesId == null)
		//		{
		//			// No stored memories yet.
		//			return new ValueTask<AIContext>(new AIContext());
		//		}

		//		// Find memories that match the current user input.
		//		var memories = this._client.LoadMemories(state.MemoriesId, string.Join("\n", context.AIContext.Messages?.Select(x => x.Text) ?? []));

		//		// Return a new message that contains the text from any memories that were found.
		//		return new ValueTask<AIContext>(new AIContext
		//		{
		//			Messages = [new ChatMessage(ChatRole.User, "Here are some memories to help answer the user question: " + string.Join("\n", memories.Select(x => x.Text)))]
		//		});
		//	}

		//	protected override async ValueTask StoreAIContextAsync(InvokedContext context, CancellationToken cancellationToken = default)
		//	{
		//		var state = this._sessionState.GetOrInitializeState(context.Session);
		//		// Create a memory container in the service for this session
		//		// and save the returned id in the session.
		//		state.MemoriesId ??= this._client.CreateMemoryContainer();
		//		this._sessionState.SaveState(context.Session, state);

		//		// Use the service to extract memories from the user input and agent response.
		//		await this._client.StoreMemoriesAsync(state.MemoriesId, context.RequestMessages.Concat(context.ResponseMessages ?? []), cancellationToken);
		//	}

		//	public class State
		//	{
		//		public string? MemoriesId { get; set; }
		//	}
		//}
	}
}
