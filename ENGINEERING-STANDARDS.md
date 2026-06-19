# MARVIS Engineering Standards

## Core Principle

Code must be:

* Maintainable
* Modular
* Reusable
* Testable
* Scalable
* Enterprise-grade

Avoid over-engineering.

---

# Architecture Rules

Use Clean Architecture.

Layers:

Frontend
→ API
→ Application
→ Domain
→ Infrastructure

Dependencies always point inward.

Never allow:

Infrastructure → UI

coupling.

---

# Backend Standards

## .NET Rules

Use:

* .NET 8
* CQRS
* MediatR
* FluentValidation

Structure:

src/

* API
* Application
* Domain
* Infrastructure

---

# API Standards

Every endpoint must:

* Validate request
* Return standard response
* Log errors

Response format:

{
"success": true,
"message": "",
"data": {}
}

---

# Database Standards

Use:

PostgreSQL

Rules:

* UUID Primary Keys
* Soft Delete
* Audit Columns

Required Columns:

CreatedAt
CreatedBy
UpdatedAt
UpdatedBy

---

# Repository Rules

Avoid generic repositories.

Create feature-specific repositories.

BAD:

UserRepository
TicketRepository

GOOD:

GetLeaveBalanceRepository
CreateTicketRepository

Only abstract when duplicated 3+ times.

---

# Service Rules

Never create services for one function.

BAD:

UserNameFormatterService

GOOD:

UserService

containing:

* GetUser
* UpdateUser
* GetPermissions

Group related logic.

---

# Function Rules

Functions should:

* Have one responsibility
* Avoid duplication
* Be reusable

Do not create wrappers around single-line functions.

BAD:

GetCurrentTime()

returns DateTime.Now

GOOD:

Use DateTime.UtcNow directly.

---

# AI Agent Standards

Agent must be tool-driven.

Never hardcode workflows.

Agent Flow:

Intent
↓
Tool Selection
↓
Execution
↓
Validation
↓
Response

---

# LangGraph Standards

Each node must:

* Have clear responsibility
* Return typed state

Avoid large nodes.

Maximum:

150 lines per node.

---

# Tool Standards

Every tool must implement:

ITool

Methods:

* Validate()
* Execute()
* Describe()

No duplicated tool logic.

---

# RAG Standards

Chunk Size:

800-1200 tokens

Overlap:

100-200 tokens

Embedding cache required.

---

# Redis Standards

Use Redis for:

* Session Cache
* Conversation Cache
* Embedding Cache
* Tool Result Cache

Do not cache everything.

---

# Frontend Standards

Stack:

* Next.js
* Tailwind
* ShadCN

Rules:

* Server Components first
* Client Components only when necessary

---

# React Rules

Prefer:

Custom Hooks

Avoid:

Massive Components

Maximum:

300 lines per component.

Split only when necessary.

---

# UI Standards

Single design system.

Reuse:

* Buttons
* Cards
* Tables
* Dialogs

Never duplicate components.

---

# SignalR Standards

Use:

Single Hub

ChatHub

Features:

* Streaming Responses
* Typing Status
* Notifications

Do not create multiple hubs unless required.

---

# Security Standards

Never:

* Store secrets in code
* Store tokens in localStorage

Use:

* Environment Variables
* HttpOnly Cookies

---

# Logging Standards

Use structured logging.

Required:

* RequestId
* UserId
* AgentId
* ToolName

---

# Docker Standards

One responsibility per container.

Required:

* frontend
* api
* ollama
* qdrant
* postgres
* redis
* keycloak
* nginx

---

# CI/CD Standards

GitHub Actions

Pipeline:

Build
→ Test
→ Lint
→ Security Scan
→ Deploy

Deployment must fail if tests fail.

---

# Testing Standards

Minimum Coverage:

80%

Required:

* Unit Tests
* Integration Tests

---

# Naming Standards

Classes:

PascalCase

Methods:

PascalCase

Variables:

camelCase

Constants:

UPPER_CASE

---

# Performance Rules

Avoid:

N+1 Queries

Always:

* Paginate
* Filter
* Cache expensive operations

---

# Code Quality Rules

Before creating:

* Service
* Repository
* Component
* Helper

Check whether existing code can be reused.

Rule:

If functionality is less than 20 lines and used only once, keep it local.

Do not create abstractions prematurely.

---

# Enterprise Goal

Build MARVIS as if it will eventually support:

* 10,000 Users
* Multiple Organizations
* Multiple AI Agents
* Multiple Knowledge Bases

without major architectural rewrites.
