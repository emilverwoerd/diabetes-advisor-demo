using DiabetesAdvisor.Domain.Interfaces;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using ChatRole = Microsoft.Extensions.AI.ChatRole;

namespace DiabetesAdvisor.Agents.Services
{
    public class AgentService([FromKeyedServices("TreatmentOptimizationAgent")] AIAgent treatmentOptimizationAgent, [FromKeyedServices("GlucosePatternAgent")] AIAgent glucosePatternAgent, [FromKeyedServices("PredictionAgent")] AIAgent predictionAgent, [FromKeyedServices("RiskAndActionAgent")] AIAgent riskAndActionAgent, [FromKeyedServices("TriageAgent")] AIAgent triageAgent) : IAgentService
    {
        public async Task<string> AskTreatmentOptimizationAsync(string query)
        {
            var messages = new List<ChatMessage> { new(ChatRole.User, query) };
            var response = await InvokeTreatmentAgentAsync(messages);
            return response.Text?.ToString() ?? "No response generated.";
        }

        public async Task<string> AskGlucosePatternAsync(string query)
        {
            var messages = new List<ChatMessage> { new(ChatRole.User, query) };
            var response = await InvokeGlucosePatternAgentAsync(messages);
            return response.Text?.ToString() ?? "No response generated.";
        }

        public async Task<string> AskRiskAndPredictionAsync(string query)
        {
            var messages = new List<ChatMessage> { new(ChatRole.User, query) };
            var response = await InvokePredictionAndRiskAgentAsync(messages);
            return response.Text?.ToString() ?? "No response generated.";
        }

        private async Task<ChatResponseUpdate> InvokeTreatmentAgentAsync(IEnumerable<ChatMessage> chatHistory)
        {
            var txt = "";
            await foreach (var response in treatmentOptimizationAgent.RunStreamingAsync(chatHistory))
            {
                txt += response.Text;
            }

            return new ChatResponseUpdate(ChatRole.Assistant, txt);
        }

        private async Task<ChatResponseUpdate> InvokeGlucosePatternAgentAsync(IEnumerable<ChatMessage> chatHistory)
        {
            var txt = "";
            await foreach (var response in glucosePatternAgent.RunStreamingAsync(chatHistory))
            {
                txt += response.Text;
            }

            return new ChatResponseUpdate(ChatRole.Assistant, txt);
        }

        private async Task<ChatResponseUpdate> InvokePredictionAndRiskAgentAsync(IEnumerable<ChatMessage> chatHistory)
        {
            var aiWorkflow = AgentWorkflowBuilder.CreateHandoffBuilderWith(triageAgent)
                .WithHandoff(triageAgent, riskAndActionAgent, "gives the question to determine the risk")
                .WithHandoff(triageAgent, predictionAgent, "gives the question to determine the prediction")
                .WithHandoff(riskAndActionAgent, triageAgent, "gives the result back to triage to interpet it")
                .WithHandoff(predictionAgent, triageAgent, "gives the result back to triage to interpet it")
                .Build();

            var aiWorkflowAgent = aiWorkflow.AsAIAgent();

            var txt = "";
            await foreach (var response in aiWorkflowAgent.RunStreamingAsync(chatHistory))
            {
                txt += response.Text;
            }

            // Execute workflow and process events
            //StreamingRun run = await InProcessExecution.Default.RunStreamingAsync(aiWorkflow, chatHistory);
            //await run.TrySendMessageAsync(new TurnToken(emitEvents: true));

            //await foreach (WorkflowEvent evt in run.WatchStreamAsync())
            //{
            //    if (evt is AgentResponseUpdateEvent e)
            //    {
            //        Console.WriteLine($"{e.ExecutorId}: {e.Data}");
            //    }
            //    else if (evt is WorkflowOutputEvent outputEvt)
            //    {
            //        txt += string.Join(Environment.NewLine, (List<ChatMessage>)outputEvt.Data!);
            //        break;
            //    }
            //}


            return new ChatResponseUpdate(ChatRole.Assistant, txt);
        }
    }
}
