using System.ComponentModel;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace MAF_Console_1
{
	internal class Program
	{
		static async Task Main(string[] args)
		{
			//Chat Client Config
			var chatClient = new OllamaChatClient(
				new Uri("http://localhost:11434"),
				modelId: "llama3.2");

			//Tools
			AIFunction weatherFunction = AIFunctionFactory.Create(GetWeather);
			AIFunction approvalRequiredWeatherFunction = new ApprovalRequiredAIFunction(weatherFunction);

			//Chat Agent with instructions
			AIAgent chatAgent = new ChatClientAgent(chatClient, 
				instructions: "You are a helpful chat assistant.",
				tools: [approvalRequiredWeatherFunction]
				);

			//Create a session for the agent
			AgentSession session = await chatAgent.CreateSessionAsync();
			//Run the agent with a request that requires approval
			AgentResponse response = await chatAgent.RunAsync("What is the weather like in Amsterdam?", session);
			//Check if the response contains a tool approval request
			var functionApprovalRequests = response.Messages
							.SelectMany(x => x.Contents)
							.OfType<ToolApprovalRequestContent>()
							.ToList();
			//If there is a tool approval request, we can approve it and run the agent again
			ToolApprovalRequestContent requestContent = functionApprovalRequests.First();
			Console.WriteLine($"We require approval to execute '{requestContent.ToolCall.CallId}'");
			//Approve the tool call and run the agent again
			var approvalMessage = new ChatMessage(ChatRole.User, [requestContent.CreateResponse(true)]);
			//Console.WriteLine(await chatAgent.RunAsync(approvalMessage, session));

			await foreach (var update in chatAgent.RunStreamingAsync(approvalMessage, session))
			{
				Console.Write(update);
			}

		}

		[Description("Get the weather for a given city.")]
		static string GetWeather([Description("The city to get the weather for.")] string city)
		{
			return $"The weather of {city} is pleasnt with sunny side.";
		}
	}
}
