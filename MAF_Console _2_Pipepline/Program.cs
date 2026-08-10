using System.Runtime.CompilerServices;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace MAF_Console__2_Pipepline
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
			AIAgent chatAgent = new ChatClientAgent(chatClient,
					instructions: "You are a helpful chat assistant."
				);

			await foreach (var update in chatAgent.RunStreamingAsync("What is the weather like in Amsterdam?"))
			{
				Console.Write(update);
			}

			// --------------------------------------Middleware------------------------------------

			//Types of middleware we can execute in MAF
			//1. Agent level middleware - runs on every request to the agent
			//2. Functions calling middleware
			//3. ChatClient middleware - runs on every request to the chat client

			//AGENT LEVEL MIDDLEWARE
			//var middlewareEnabledAgent = chatAgent
			//	.AsBuilder()
			//		.Use(runFunc: CustomAgentRunMiddleware, runStreamingFunc: CustomAgentRunStreamingMiddleware)
			//	.Build();
			//await foreach (var update in middlewareEnabledAgent.RunStreamingAsync("What is the weather like in Amsterdam?"))
			//{
			//	Console.Write(update);
			//}

			// --------------------------------------X-Middleware-X--------------------------------
		}

		//public static async Task<AgentResponse> CustomAgentRunMiddleware(
		//	IEnumerable<ChatMessage> messages,
		//	AgentSession? session,
		//	AgentRunOptions? options,
		//	AIAgent innerAgent,
		//	CancellationToken cancellationToken)
		//{
		//	Console.WriteLine(messages.Count());
		//	var response = await innerAgent.RunAsync(messages, session, options, cancellationToken).ConfigureAwait(false);
		//	Console.WriteLine(response.Messages.Count);
		//	return response;
		//}

		//public static async IAsyncEnumerable<AgentResponseUpdate> CustomAgentRunStreamingMiddleware(
		//	IEnumerable<ChatMessage> messages,
		//	AgentSession? session,
		//	AgentRunOptions? options,
		//	AIAgent innerAgent,
		//	[EnumeratorCancellation] CancellationToken cancellationToken)
		//{
		//	Console.WriteLine("Message - " + messages.Count() + " | Agent: " + innerAgent.ToString());
		//	List<AgentResponseUpdate> updates = [];
		//	await foreach (var update in innerAgent.RunStreamingAsync(messages, session, options, cancellationToken))
		//	{
		//		updates.Add(update);
		//		yield return update;
		//	}

		//	Console.WriteLine(updates.ToAgentResponse().Messages.Count);
		//}

		//public static async ValueTask<object?> CustomFunctionCallingMiddleware(
		//	AIAgent agent,
		//	FunctionInvocationContext context,
		//	Func<FunctionInvocationContext, CancellationToken, ValueTask<object?>> next,
		//	CancellationToken cancellationToken)
		//{
		//	Console.WriteLine($"Function Name: {context!.Function.Name}");
		//	var result = await next(context, cancellationToken);
		//	Console.WriteLine($"Function Call Result: {result}");

		//	return result;
		//}
	}
}
