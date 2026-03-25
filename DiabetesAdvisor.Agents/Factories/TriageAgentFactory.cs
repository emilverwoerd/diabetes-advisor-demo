namespace DiabetesAdvisor.Agents.Factories
{
    internal class TriageAgentFactory : BaseAIAgentFactory
    {
        public override string Name => "Triage Agent";

        public override string Description => "An agent that helps with triaging patient queries about risk and treatment options . ALWAYS handoff to another agent.";

        public override string Instructions => "Routes messages to the appropriate specialist agent";
    }
}
