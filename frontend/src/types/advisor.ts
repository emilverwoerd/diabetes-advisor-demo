export type AgentType = 'TreatmentOptimization' | 'GlucosePattern' | 'PredictionAndRiskAndAction';

export interface AskAdvisorPayload {
  query: string;
  agentType: AgentType;
}

export interface AskAdvisorResponse {
  response: string;
}
