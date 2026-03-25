import axios from 'axios';
import type { DashboardDataDto } from '../types/dashboard';
import type { AgentType, AskAdvisorPayload, AskAdvisorResponse } from '../types/advisor';

const api = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5273',
  timeout: Number(import.meta.env.VITE_API_TIMEOUT_MS) ?? 300000,
});

export const getDashboardData = async (userId: string) => {
  const response = await api.get<DashboardDataDto>(`/api/dashboard/${userId}`);
  return response.data;
};

export const askAdvisor = async (payload: AskAdvisorPayload, signal?: AbortSignal) => {
  const response = await api.post<AskAdvisorResponse>('/api/advisor/ask', payload, { signal });
  return response.data;
};

export const agentOptions: Array<{ label: string; value: AgentType }> = [
  { label: 'Treatment Optimization', value: 'TreatmentOptimization' },
  { label: 'Glucose Pattern Review', value: 'GlucosePattern' },
  { label: 'Prediction and Risk', value: 'PredictionAndRiskAndAction' },
];
