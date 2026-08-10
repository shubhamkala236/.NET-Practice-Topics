using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace MAF_Console_3_Sessions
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
			Console.WriteLine(first);
			Console.WriteLine(second);

			// Persist and restore later
			var serialized = await agent.SerializeSessionAsync(session);
			AgentSession resumed = await agent.DeserializeSessionAsync(serialized);

			//await foreach (var update in chatAgent.RunStreamingAsync("What is the weather like in Amsterdam?"))
			//{
			//	Console.Write(update);
			//}

		}
	}
}
