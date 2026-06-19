# MARVIS: Multi-Agent Retrieval, Visualisation, and Interaction System

MARVIS is an enterprise-grade, clean-architecture AI assistant platform designed to automate and orchestrate complex business workflows (such as leave management and helpdesk ticketing) using a dynamic AI agent graph, local LLMs, and semantic vector search.

---

## 🏗️ System Architecture

MARVIS is designed around **Clean Architecture** principles and a **Multi-Agent Graph** framework. The following diagram illustrates the components and their integration:

```
                  ┌────────────────────────┐
                  │      Nginx Proxy       │
                  │       (Port 80)        │
                  └───────────┬────────────┘
                              │
         ┌────────────────────┼────────────────────┐
         ▼                    ▼                    ▼
┌──────────────────┐ ┌──────────────────┐ ┌──────────────────┐
│ Next.js Frontend │ │   .NET 8 API     │ │ Keycloak Auth    │
│   (Port 3000)    │ │   (Port 5000)    │ │   (Port 8080)    │
└──────────────────┘ └────────┬─────────┘ └──────────────────┘
                              │
          ┌─────────────┬─────┴─────────────┬─────────────┐
          ▼             ▼                   ▼             ▼
   ┌────────────┐ ┌───────────┐       ┌───────────┐ ┌───────────┐
   │ PostgreSQL │ │   Redis   │       │  Ollama   │ │  Qdrant   │
   │  (RDBMS)   │ │  (Cache)  │       │(Local LLM)│ │(Vector DB)│
   └────────────┘ └───────────┘       └───────────┘ └───────────┘
                                            ▲             ▲
                                            │             │
                                      ┌─────┴─────────────┴─────┐
                                      │ Docling Document Parser │
                                      │       (Port 8000)       │
                                      └─────────────────────────┘
```

### Clean Architecture Layers (.NET 8 Backend)
- **Domain**: Pure enterprise entities ([User](file:///c:/Projects/MARVIS/src/Domain/Entities/User.cs), [LeaveRequest](file:///c:/Projects/MARVIS/src/Domain/Entities/LeaveRequest.cs), [Ticket](file:///c:/Projects/MARVIS/src/Domain/Entities/Ticket.cs), [KnowledgeDocument](file:///c:/Projects/MARVIS/src/Domain/Entities/KnowledgeDocument.cs)), value objects, enums, and interfaces.
- **Application**: CQRS handlers (MediatR), validation, and the core [AgentGraph](file:///c:/Projects/MARVIS/src/Application/Agent/AgentGraph.cs) implementation.
- **Infrastructure**: Implementations of external services (Qdrant, Ollama, Docling, Redis, EF Core, SignalR).
- **API**: Controllers, SignalR Hubs, and Swagger integration.

---

## 🌟 Key Features

1. **Stateful Agent Graph Framework**
   - Implemented via a state-machine loop that guides the local LLM through:
     `Intent Analysis ➔ Tool Selection ➔ Tool Execution ➔ Result Validation ➔ Response Generation`
   - Handles multi-turn reasoning and recovers from errors dynamically.

2. **Enterprise Tools Integration**
   - **SqlTool**: Allows the agent to query database schemas safely for information retrieval.
   - **KnowledgeTool**: Semantic lookup across uploaded knowledge base files.
   - **ReportTool**: Generates analytics and structural reports.
   - **ApiTool**: Interacts with external HTTP APIs.

3. **Advanced Document Parsing & RAG**
   - Dedicated Python service running **FastAPI** and **IBM Docling** to extract content from PDFs, Word, Excel, PowerPoint, and Text files.
   - Semantic text chunking and vector embeddings generation via Ollama (configured for local operation).
   - High-performance vector indexing using Qdrant.

4. **Built-in Business Domains**
   - **HR / Leave Management**: Check leave balances, request leaves, and review request history.
   - **Support Ticketing System**: Create, update, view, and assign support tickets.

5. **Real-time Live UI**
   - Streamed token responses, live typing indicators, and system notifications powered by ASP.NET Core SignalR.

6. **Secure Auditing & Auth**
   - Keycloak integration out-of-the-box (OIDC/OAuth2).
   - Audit logs capture every tool invocation and state change for compliance.

---

## 🛠️ Technology Stack

| Layer | Technologies |
| :--- | :--- |
| **Frontend** | React, Next.js (App Router), Tailwind CSS, ShadCN UI |
| **Backend** | .NET 8 (C# Web API), EF Core, MediatR (CQRS), SignalR |
| **Databases** | PostgreSQL (Relational), Qdrant (Vector) |
| **Cache** | Redis (Sessions, Embeddings, LLM cache) |
| **AI / NLP** | Ollama (Local LLM), Python FastAPI + IBM Docling |
| **Identity** | Keycloak |
| **Proxy / Gateway** | Nginx |

---

## 🚀 Getting Started

### Prerequisites
Make sure you have the following installed on your machine:
- [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (for local backend development)
- [Node.js v18+](https://nodejs.org/) (for local frontend development)

### Spin up the entire environment (Recommended)
You can run the entire environment (frontend, backend, databases, AI services, identity provider) in Docker containers with a single command:

```bash
docker-compose up --build
```

Once up and running, all services are accessible via the **Nginx Proxy** on **Port 80**:

- **Frontend Application**: [http://localhost/](http://localhost/)
- **API Swagger Documentation**: [http://localhost/swagger](http://localhost/swagger)
- **Keycloak Admin Console**: [http://localhost/auth/](http://localhost/auth/) (Credentials: `admin` / `admin`)
- **Direct API Endpoint**: [http://localhost/api/](http://localhost/api/)

---

## ⚙️ Service Port Mappings

If you need to access individual services directly (bypassing Nginx), they are mapped to the following ports:

| Service | Internal Port | External Port | Purpose |
| :--- | :--- | :--- | :--- |
| `frontend` | `3000` | `3000` | Next.js Server |
| `api` | `80` | `5000` | .NET Web API |
| `keycloak` | `8080` | `8080` | IAM / User Authentication |
| `postgres` | `5432` | `5432` | Relational Database |
| `redis` | `6379` | `6379` | Cache & PubSub |
| `qdrant` | `6333` | `6333` | Vector Database HTTP |
| `ollama` | `11434` | `11434` | Local LLM Server |
| `docling-service`| `8000` | `8000` | Document Extraction REST API |

---

## 📜 Development Standards

For codebase principles, coding conventions, repository rules, and testing standards, please refer to:
👉 [MARVIS Engineering Standards](file:///c:/Projects/MARVIS/ENGINEERING-STANDARDS.md)
