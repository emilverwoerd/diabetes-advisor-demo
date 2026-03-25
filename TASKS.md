# Detailed Task List

## Phase 1: Solution Scaffolding
- [x] **1.1 Create Solution**: Run `aspire new DiabetesAdvisor` in the root folder (using Aspire CLI).
- [x] **1.2 Create Domain Project**: Run `dotnet new classlib -n DiabetesAdvisor.Domain` and add to solution.
- [x] **1.3 Create Application Project**: Run `dotnet new classlib -n DiabetesAdvisor.Application` and add to solution.
- [x] **1.4 Create Infra Persistence**: Run `dotnet new classlib -n DiabetesAdvisor.Infrastructure.Persistence` and add to solution.
- [x] **1.5 Create Infra Nightscout**: Run `dotnet new classlib -n DiabetesAdvisor.Infrastructure.Nightscout` and add to solution.
- [x] **1.6 Create Infra SyncService**: Run `dotnet new worker -n DiabetesAdvisor.Infrastructure.SyncService` and add to solution.
- [x] **1.7 Create Agents Project**: Run `dotnet new classlib -n DiabetesAdvisor.Agents` and add to solution.
- [x] **1.8 Create Frontend**: Run `npm create vite@latest frontend -- --template vue-ts` in the root.
- [x] **1.9 Add Frontend to Aspire**: Add the `frontend` project to the AppHost configuration.
- [x] **1.10 Establish Dependencies**:
    - `Application` references `Domain`.
    - `Infrastructure.*` references `Application` and `Domain`.
    - `Agents` references `Application` and `Domain`.
    - `ApiService` references `Application`, `Infrastructure.*`, and `Agents`.
    - `SyncService` references `Application`, `Infrastructure.Nightscout`, `Infrastructure.Persistence`.

## Phase 2: Domain Layer Implementation
- [x] **2.1 Define GlucoseEntry**: Create `Entities/GlucoseEntry.cs` with properties (Id, Value, Date, Trend, UserId).
- [x] **2.2 Define Treatment**: Create `Entities/Treatment.cs` with properties (Id, Insulin, Carbs, Date, Type, UserId).
- [x] **2.3 Define UserProfile**: Create `Entities/UserProfile.cs` with properties (BasalRates, ISF, ICR, UserId).
- [x] **2.4 Define Repository Interfaces**: Create `Interfaces/IGlucoseRepository.cs`, `Interfaces/ITreatmentRepository.cs`, `Interfaces/IUserProfileRepository.cs`.

## Phase 3: Infrastructure - Nightscout (Refit)
- [x] **3.1 Install Refit**: Add `Refit` and `Refit.HttpClientFactory` packages to `DiabetesAdvisor.Infrastructure.Nightscout`.
- [x] **3.2 Define Nightscout DTOs**: Create DTO classes matching Nightscout JSON (Entries, Treatments, Profile).
- [x] **3.3 Define Refit Interface**: Create `INightscoutApi.cs` with methods `GetEntriesAsync`, `GetTreatmentsAsync`, `GetProfileAsync`.
- [x] **3.4 Implement Client Wrapper**: Create `NightscoutClient` implementing a domain interface (if needed) or register Refit client directly.

## Phase 4: Infrastructure - Persistence (Cosmos DB)
- [x] **4.1 Install Cosmos Packages**:
    - Add `Microsoft.Azure.Cosmos` to `DiabetesAdvisor.Infrastructure.Persistence`.
    - **Aspire Client**: Add `Aspire.Microsoft.Azure.Cosmos` to `DiabetesAdvisor.ApiService` and `DiabetesAdvisor.Infrastructure.SyncService`.
- [x] **4.2 Implement Repositories**: Create `CosmosGlucoseRepository`, `CosmosTreatmentRepository`, `CosmosUserProfileRepository`.
- [x] **4.3 Configure Cosmos Client**: Set up dependency injection for CosmosClient in `DependencyInjection.cs` using `AddAzureCosmosClient`.

## Phase 5: Infrastructure - Sync Service
- [x] **5.1 Implement Worker**: Update `Worker.cs` in `SyncService` to run periodically (e.g., every 5 mins).
- [x] **5.2 Implement Sync Logic**:
    - Fetch data from `INightscoutApi`.
    - Map DTOs to Domain Entities.
    - Save to Cosmos DB using Repositories.
    - Handle deduplication (check if exists before insert).

## Phase 6: Agents Project (AI)
- [x] **6.1 Install Agents SDK**: Add `Microsoft.Agents.AI` (or relevant preview package) to `DiabetesAdvisor.Agents`.
- [x] **6.2 Configure Ollama**: Set up the connection to the local Ollama instance (URL, Model Name).
- [x] **6.3 Implement Skills**:
    - `GlucosePatternSkill`: Logic to analyze high/low trends.
    - `TreatmentOptimizationSkill`: Logic to compare ISF/Basal with outcomes.
- [x] **6.4 Create Agent Class**: Implement `DiabetesAdvisorAgent` that utilizes these skills and the LLM.

## Phase 7: Application Layer
- [x] **7.1 Define Use Cases**:
    - `GetDashboardDataQuery`: Returns combined glucose/treatment data.
    - `AskAdvisorCommand`: Sends user query to the Agent and returns response.
- [x] **7.2 Implement Handlers**: Create handlers for the queries/commands.

## Phase 8: API Service
- [x] **8.1 Register Services**: Configure DI in `Program.cs` for all layers (Cosmos, Refit, Agents, MediatR).
- [x] **8.2 Create Controllers**:
    - `DashboardController`: Endpoint for dashboard data.
    - `AdvisorController`: Endpoint for AI advisor queries.
## Phase 9: Orchestration (AppHost)
- [x] **9.1 Install Hosting Packages**: Add `Aspire.Hosting.Azure.CosmosDB` to `DiabetesAdvisor.AppHost`.
- [x] **9.2 Add Cosmos Resource**: Configure `AddAzureCosmosDB` in `Program.cs`.
- [x] **9.3 Add Ollama Resource**: Configure a container or external resource for Ollama.
- [x] **9.4 Configure Projects**: Wire up `ApiService`, `Web`, and `SyncService` with necessary connection strings and environment variables.
- [x] **9.2 Add Ollama Resource**: Configure a container or external resource for Ollama.
- [x] **9.3 Configure Projects**: Wire up `ApiService`, `Web`, and `SyncService` with necessary connection strings and environment variables.

## Phase 10: Frontend (Vite)
- [x] **10.1 Install Dependencies**: `npm install axios recharts lucide-vue-next`.
- [x] **10.2 Create API Client**: Setup axios instance with base URL from Aspire service discovery.
- [x] **10.3 Build Dashboard**: Create `Dashboard.vue` with Recharts graph.
- [x] **10.4 Build Advisor Chat**: Create `Advisor.vue` with chat interface.
- [x] **10.5 Integrate**: Connect components to the API.
