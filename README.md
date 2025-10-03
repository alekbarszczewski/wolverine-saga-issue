# Wolverine Saga Static Code Generation Bug Reproduction

## Purpose

This repository demonstrates a bug in Wolverine's static code generation for saga handlers. While saga handler code is generated correctly, required saga-provider files are missing, causing runtime exceptions when running in production mode with static code generation.

## The Issue

When using Wolverine with static code generation enabled for sagas:
- Saga handler files are generated successfully (`StartSagaHandler*.cs`, `StopSagaHandler*.cs`)
- However, required Marten document provider files for saga state (e.g., `MySagaProvider785007017.cs`) are **not generated**
- This causes `JasperFx.CodeGeneration.ExpectedTypeMissingException` at runtime when processing saga messages

### Error Details

```
JasperFx.CodeGeneration.ExpectedTypeMissingException: Could not load expected pre-built types for code file MySagaProvider785007017 (Marten.Internal.CodeGeneration.DocumentProviderBuilder) from assembly WebApplication1, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null.
```

## Reproduction Steps

### Prerequisites

- Docker (for PostgreSQL)
- .NET SDK

### Step 1: Start PostgreSQL

```bash
docker-compose up
```

This starts a PostgreSQL instance required for Wolverine/Marten persistence.

### Step 2: Run with Dynamic Code Generation (Works)

```bash
make dev
```

**Expected behavior:** Application starts successfully and processes saga messages (`StartSaga` and `StopSaga`) without errors.

**Sample output:**
```
info: WebApplication1.StartSaga[0]
      Starting to process WebApplication1.StartSaga (08de0247-6222-fb5e-acde-480011220000)
info: WebApplication1.StartSaga[104]
      Successfully processed message WebApplication1.StartSaga#08de0247-6222-fb5e-acde-480011220000
```

### Step 3: Generate Static Code

```bash
make codegen
```

**Observed behavior:** Code generation runs and creates handler files, but **does not create saga provider files**.

**Generated files:**
- ✅ `Internal/Generated/WolverineHandlers/StartSagaHandler1418939917.cs`
- ✅ `Internal/Generated/WolverineHandlers/StopSagaHandler1418939917.cs`
- ✅ `Internal/Generated/EventStore/EventStorage.cs`
- ✅ `Internal/Generated/DocumentStorage/DeadLetterEventProvider*.cs`
- ❌ `Internal/Generated/DocumentStorage/MySagaProvider*.cs` (MISSING)

### Step 4: Run with Static Code Generation (Fails)

```bash
make prod
```

**Observed behavior:** Application starts but fails when processing saga messages with `ExpectedTypeMissingException`.

**Error output:**
```
fail: WebApplication1.StartSaga[105]
      Failed to process message WebApplication1.StartSaga#08de0247-d69a-700c-acde-480011220000
      JasperFx.CodeGeneration.ExpectedTypeMissingException: Could not load expected pre-built types for code file MySagaProvider785007017 (Marten.Internal.CodeGeneration.DocumentProviderBuilder) from assembly WebApplication1
```

## Expected vs. Actual Behavior

### Expected
Static code generation should create all necessary files including:
- Saga handler classes
- Marten document provider classes for saga state persistence

### Actual
Static code generation creates saga handlers but **omits** the Marten document providers for saga entities, causing runtime failures.

## Project Structure

```
Solution1/
├── WebApplication1/
│   ├── Program.cs              # Application entry point
│   ├── MySaga.cs               # Saga definition
│   ├── Properties/
│   │   └── launchSettings.json # Development/Production/Codegen profiles
│   ├── Internal/Generated/     # Generated code directory
│   └── docker-compose.yml      # PostgreSQL container
├── Makefile                    # Build commands
└── README.md                   # This file
```

## Environment

- Wolverine: 4.12.2.0
- Marten: 8.11.0.0
- JasperFx.CodeGeneration: 1.6.1.0
- .NET Runtime: (as per project configuration)

## Workaround

Currently, the only workaround is to use dynamic code generation in production, which increases startup time and resource utilization.