# Diabetes Advisor - Project Plan

## Technology Stack
- **Framework**: .NET 10
- **Orchestration**: .NET Aspire 13
- **Frontend**: Vite (Vue + TypeScript)
- **AI**: Ollama (Local LLM)
- **Database**: Cosmos DB

## 1. Project Scaffolding (Clean Architecture)
- [x] **Initialize Solution**: Create the .NET Aspire solution structure.
  - Command: `aspire new DiabetesAdvisor` (using Aspire CLI)
- [x] **Core Layers**:
  - `DiabetesAdvisor.Domain`: Class library for Entities (Glucose, Treatment, User) and Repository Interfaces.
  - `DiabetesAdvisor.Application`: Class library for Use Cases, Interfaces, and DTOs.
- [x] **Infrastructure Layers**:
  - `DiabetesAdvisor.Infrastructure.Persistence`: Class library for Cosmos DB repositories.
  - `DiabetesAdvisor.Infrastructure.Nightscout`: Class library for Nightscout API client.
## 2. Orchestration (.NET Aspire)
- [ ] **AppHost Configuration**:
  - Register `DiabetesAdvisor.ApiService` as a project resource.
  - Register `DiabetesAdvisor.Web` (Vite) as an executable resource (running `npm run dev`).
  - **Add Cosmos DB Resource**: Provision a Cosmos DB emulator or connection.
  - **Add Ollama Resource**: Configure an Ollama container or local connection for AI inference.
  - Configure service discovery so the Frontend can call the Backend.
  - Manage secrets for Nightscout API URL and Token.

## 3. Backend Implementation (Clean Architecture)
- [ ] **Domain Layer**:
  - Define Entities: `GlucoseEntry`, `Treatment`, `UserProfile` (Basal, ISF, IC).
  - Define Interfaces: `INightscoutRepository`, `IAgentService`.
- [ ] **Infrastructure Layer**:
  - **Persistence Project**: Implement Repositories using Cosmos SDK.
  - **Nightscout Project**: Implement HTTP client using **Refit** to fetch Entries, Treatments, and Profile data.
  - **SyncService Project**: Implement `NightscoutSyncService` (BackgroundService) to **synchronize data from Nightscout to Cosmos DB**.
- [ ] **Agents Project**:
  - Implement `DiabetesAdvisorAgent` using `Microsoft.Agents.AI`.
  - **Model**: Connect to Ollama (e.g., `llama3` or `phi3`).
  - **Skills**: Implement `AnalyzePatterns` and `ReviewSettings`. Incorporate Basal Rates and ISF into treatment analysis.
- [ ] **Application Layer**:
  - Implement Use Cases: `GetGlucoseHistoryQuery`, `AskAdvisorCommand`.
- [ ] **API Layer**:
  - Controllers/Endpoints to expose Application Use Cases.
  - Define the Agent Persona: "Diabetes Management Advisor".
  - Expose an endpoint (e.g., `/api/advisor/ask`) to receive user queries and return AI insights.

## 4. Frontend Implementation (Vite / Vue)
- [ ] **Setup**:
  - Install libraries: `axios` (API calls), `recharts` (Visualization), `lucide-vue-next` (Icons).
- [ ] **Dashboard Component**:
  - Render a multi-axis chart showing Glucose levels (line) and Insulin/Carbs (bars/points).
- [ ] **Advisor Component**:
  - Interface to request an analysis (e.g., "Analyze last 24 hours").
  - Display the AI's markdown-formatted recommendations.

## 5. Deployment & Testing
- [ ] **Local Testing**: Run `dotnet run` in the AppHost to launch the Aspire Dashboard, API, and Frontend.
- [ ] **Validation**: Verify data accuracy against Nightscout and check AI response relevance.
