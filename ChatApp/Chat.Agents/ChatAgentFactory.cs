using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OllamaSharp;

namespace Chat.Agents
{
	public static class ChatAgentFactory
	{
		public static IChatClient CreateOllamaChatClient(string endpoint, string model)
		{
			return new OllamaApiClient(new Uri(endpoint), model);
		}

		// Wraps the chat client into an AIAgent with our system instructions.
		// No persistence yet — that's Phase 6. This just proves the model talks back.
		public static AIAgent CreateAgent(IChatClient chatClient)
		{
			return chatClient.AsAIAgent(
				instructions: "You are a helpful assistant.",
				name: "Assistant");
		}
	}
}
