# Aegis Platform Architecture

Aegis is organized as independent layers with explicit contracts between them.

## Layers

- `Aegis.UI`: WPF frontend, dashboards, visualization, and user workflows.
- `Aegis.Core`: runtime, IPC contracts, state management, event routing, behavior intelligence, prioritization, offline capability status, and command-center composition.
- `Aegis.Diagnostics`: system scanning, event analysis, stability analysis, advanced root-cause analysis, and hardware diagnostics.
- `Aegis.Monitoring`: live telemetry, workload awareness, performance tracking, trend analysis, long-term aging models, polling budgets, and passive collection policy.
- `Aegis.Automation`: autonomous maintenance decisions, visual automation studio workflows, scheduled workflows, rules, maintenance orchestration, and throttling decisions.
- `Aegis.Repair`: repair validation, rollback requirements, and safe execution gates.
- `Aegis.Plugins`: SDK contracts, plugin loading, capability registration, and isolation metadata.
- `Aegis.Data`: SQLite stores, schema migrations, integrity checks, and query boundaries.

## Rules

- UI requests work through commands and contracts; it does not mutate system state directly.
- State-changing work must preserve rollback metadata when risk is non-trivial.
- Monitoring must respect idle CPU, memory, disk, battery, and thermal budgets.
- Autonomous maintenance may schedule, delay, or remind, but must not delete files or execute repairs without an explicit user-approved policy.
- Workload awareness must protect gaming, streaming, rendering, development, virtual machine, and battery-saving sessions from disruptive maintenance.
- Plugins must declare permissions and isolation requirements before registration.
- Data migrations must be idempotent and versioned.

## Phase 12 Autonomous Operations

Phase 12 adds a local intelligence loop:

1. `Aegis.Monitoring` classifies workload and long-term device aging signals.
2. `Aegis.Core` turns behavior signals into personalized insights and ranked priorities.
3. `Aegis.Diagnostics` correlates events, update/service issues, driver warnings, thermal events, and behavior into probable root-cause cases.
4. `Aegis.Automation` decides whether to run safe scans, queue work overnight, delay for workload protection, or require approval.
5. `Aegis.Data` stores autonomous-operation tables with schema version `4`.

The loop is local-first and deterministic. Cloud services are not required for recommendations, automation decisions, reports, or diagnostics.
