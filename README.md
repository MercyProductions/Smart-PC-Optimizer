# Aegis Smart PC Optimizer

Aegis Smart PC Optimizer is now part of the Aegis Desktop Platform ecosystem for Windows 10/11. It is built with C#, .NET 8, WPF, MVVM-style UI layers, local services, reusable modules, and shared platform libraries. It is designed as a safe, transparent PC health and operations suite, not a registry cleaner.

## Safety Principles

- No telemetry, cloud dependency, paid API, hidden persistence, or malware-like behavior.
- No one-click registry cleaning.
- Cleanup is limited to known safe cache/temp locations.
- User documents, downloads, pictures, videos, desktop files, saved games, game folders, and unknown folders are excluded.
- Startup entries are disabled, not deleted.
- Microsoft services are never disabled automatically.
- Risky actions create restore-point attempts and/or rollback records when supported.
- Every scan, cleanup, repair, and rollback action is logged locally.
- Dry-run mode is enabled by default so changes can be previewed before they are applied.
- Risky actions show explicit warning confirmations.

## Features

- Dashboard with PC health score, CPU/RAM/disk usage, boot health, storage status, startup impact, background process load, update/security status, last scan time, and recoverable-space estimate.
- Smart scanner for startup bloat, background load, safe cleanup opportunities, low disk space, Defender/firewall service status, service issues, TRIM warnings, and critical Event Viewer warnings.
- Safe cleanup engine for user temp, Windows temp, Recycle Bin, crash dumps, Windows Error Reporting, Delivery Optimization cache, thumbnail cache, DirectX shader cache, and browser cache detection with explicit consent.
- Startup manager for Registry Run keys, Startup folders, and logon scheduled tasks.
- Process optimizer with process path, publisher, resource use, ignore list, system-critical protection, and confirmation before ending processes.
- Services analyzer focused on failed/stopped auto-start services and third-party services.
- Reversible Gaming Mode that switches to High Performance or Ultimate Performance power plans when available and restores the previous plan.
- Privacy cleaner for recent files, Run history, Explorer typed paths, and clipboard content. Saved passwords are not cleared.
- Repair tools for DNS flush, Winsock reset, SFC, DISM, Windows Update cache clearing, Explorer restart, icon cache rebuild, and CHKDSK suggestion.
- History and rollback page for startup changes, scheduled task changes, privacy registry backups, and power-plan restore records.
- Restore History page with Undo Last Optimization and rollback self-test.
- Real scan reports generated after every scan with TXT/JSON export and optional PDF export.
- Diagnostics mode for Defender, Firewall, Windows Update, storage health, failed services, Event Viewer critical errors, and system file indicators.
- Scheduled maintenance reminder settings and in-app notification support without hidden persistence.
- Settings for auto scan, restore-point behavior, ignore list, accent color, verbose logging, and safe mode only.
- Release packaging structure with Inno Setup script, version metadata, updater manifest template, release notes, and signing placeholder.
- Smart Maintenance Mode for safe recurring scans, ignored-item learning, recurring-issue detection, and before/after trends.
- Health Timeline for daily/weekly health score, storage, startup, service, event, update, and security history.
- System Readiness integration writes local JSON handoff files for Aegis Automatic Troubleshooter.
- App Profiles for gaming, work, development, low-power laptop, and maximum performance workflows.
- Smart Alerts and Deep Reports for command-center style Windows health monitoring.
- Real-Time Monitor for local CPU, RAM, disk activity, GPU, thermal, fan, network, process spike, service failure, and disk health telemetry.
- Predictive Health for early warnings around crash frequency, BSOD indicators, RAM pressure, startup slowdown, storage growth, thermal stress, and disk-risk trends.
- Deep Startup Analyzer with startup grouping, timing estimates, dependency hints, delayed-start candidates, and boot impact scores.
- Advanced Service Intelligence classifies Microsoft, third-party, driver-related, security, and game-launcher services and flags crash/restart-loop signals.
- System Inventory and Driver Intelligence for hardware, installed software, runtimes, graphics APIs, disabled/outdated/crash-prone driver guidance, and local diagnostics only.
- Gaming Intelligence for launcher detection, overlay conflict checks, latency suggestions, reversible power guidance, and confirmation-gated Clean Launch Mode.
- Plugin Center for built-in and manifest-based optimizer, diagnostic, monitoring, and repair plugin descriptors.
- Local AI Recommendations uses offline rules and ignored-item learning. It does not call cloud APIs.
- Operations Ecosystem layer with separate frontend UI, reusable Core library, optional Windows service host, monitoring engine, optimization engine, repair workflow engine, plugin-host policy, and structured IPC contracts.
- Aegis Agent Framework with Storage, Startup, Repair, Service Health, Gaming, Driver, and Network agents that scan, score, recommend, and plan rollback.
- Unified structured logging with SQLite, JSON snapshots, and rotating logs for scan, repair, optimization, error, security, and performance history.
- Configurable Rules Engine that converts thresholds into recommendations, alerts, suggested repairs, and queued maintenance actions.
- Multi-layer scan modes: Quick, Standard, Deep, Gaming Readiness, Stability, Startup Audit, and Thermal Audit.
- Operations Ecosystem page for core service status, agents, scan modes, rules, workflows, integrations, security posture, update posture, heatmaps, and recent logs.
- Secure updater framework for delta patch planning, update verification, version rollback, release channels, and staged rollout support.
- Security-hardening scaffolding for signed-binary support, integrity validation, crash recovery, safe-mode policy, corruption detection, plugin isolation, and future sandboxed execution.
- Unified Aegis Launcher for Smart PC Optimizer, Automatic Troubleshooter, Network Tools, Monitoring Tools, and future utilities.
- Modular platform packages: Aegis.Shared, Aegis.Core, Aegis.UI, Aegis.Services, Aegis.Diagnostics, and Aegis.Plugins.
- Shared WPF design system with reusable sidebar, graph card, scan card, status badge, alert, notification, modal, overlay, and timeline controls.
- Unified local-only telemetry engine for performance, errors, device state, optimization history, thermal history, battery, network, services, drivers, and startup signals.
- Device Intelligence Layer correlates issues across tools into unified health scores, predictive warnings, and cross-system recommendations.
- Internal task scheduler supports scheduled scans, conditional tasks, cleanup reminders, repair workflows, priorities, rollback checkpoints, and execution logs.
- Portable Rescue Mode definitions for portable diagnostics, safe-mode tools, emergency repair, and offline recovery.
- Cloud-optional settings scaffold for future account sync, report sync, device dashboard, and remote notifications. Offline mode remains the default.
- Plugin Marketplace catalog for monitoring, cleanup, repair, hardware diagnostics, UI themes, and automation packs.
- Advanced Hardware Diagnostics layer for SMART, thermals, power usage, battery wear, fan monitoring, memory stress signals, and GPU stability signals.
- Professional Reporting layer for PDF, technician, gaming readiness, stability, and maintenance-history reports.
- Autonomous Correlation Engine that maps related symptoms into root-cause chains instead of treating startup, disk, memory, driver, update, thermal, and gaming signals as isolated findings.
- System Knowledge Graph for process, service, driver, scheduled task, startup entry, hardware, installed software, and Event Viewer relationships.
- Diagnostic workflows for high idle CPU, startup disk pressure, browser memory pressure, failed Windows updates, driver/BSOD instability, and gaming stability.
- Local AI-assisted recommendations with plain-English explanations, impact ranking, ignored-recommendation learning, and profile-aware guidance.
- Real-time event pipeline for service crashes, application hangs, thermal spikes, disk saturation, memory pressure, network instability, and driver failure alerts.
- Health profiles for gaming stability, streaming readiness, developer workstations, office workstations, low-end hardware, and laptop battery optimization.
- Simulation/preview mode for before/after projections around startup delay, RAM relief, gaming clean launch load, repair reliability, and stability risk.
- Performance baselines and anomaly detection for normal CPU, RAM, disk, thermal, boot-time, and background process behavior.
- Device Recovery Framework with checkpoints, rollback chain planning, safe recovery mode, failed optimization recovery, and repair snapshots.
- Advanced visualization artifacts for relationship maps, timeline analysis, resource heatmaps, startup dependency trees, and health trend graphs.
- Unified System State Engine continuously models health, stability, thermal state, resource pressure, driver state, security posture, storage condition, and network reliability.
- Reliability scoring for stability, gaming, storage health, security, thermal behavior, startup efficiency, network reliability, and Overall Device Health.
- Reliability Engineering logic detects crash precursors, gradual degradation, repeated instability, slow startup trends, memory leak behavior, thermal deterioration, and disk response slowdown.
- Advanced Repair Intelligence uses validate, isolate, simulate, execute safely, verify, and rollback stages so repairs are engineered rather than random.
- Local rules and automation engine supports threshold-based alerts, cleanup recommendations, startup audit suggestions, diagnostic bundle prompts, and repair workflow suggestions.
- Secure diagnostic bundles export local system state, reliability patterns, event summaries, storage intelligence, runtime mapping, and privacy review notes for support workflows.
- Multi-device awareness scaffold supports future device comparison, shared presets, and diagnostics history while remaining fully offline by default.
- Advanced Storage Intelligence flags SSD wear indicators, large capacity pressure, duplicate/archive candidates, game storage usage, and cache growth patterns without auto-deleting data.
- Driver and Runtime Environment Mapping tracks driver state, .NET, Visual C++, DirectX, Vulkan, OpenGL, GPU API support, and missing-dependency guidance.
- Aegis Maintenance Center centralizes repairs, cleanup, monitoring, recommendations, rollbacks, health history, device insights, diagnostic bundles, and prevention priorities.
- Aegis Runtime Core connects monitoring, diagnostics, automation, plugin management, scheduling, event routing, permissions, logging, and health scoring into one local operations runtime.
- Internal Event Bus persists local publish/subscribe events so monitoring signals, repair suggestions, gaming guidance, maintenance reminders, and notifications can coordinate safely.
- Cross-Module Intelligence links troubleshooter, optimizer, monitoring, reliability, storage, runtime, and recommendation context into likely root-cause explanations.
- Unified Notification and Alert Center separates critical alerts, live warnings, silent recommendations, maintenance reminders, timeline events, and repair suggestions with snooze/ignore learning support.
- Advanced Automation Workflows model multi-step reversible flows such as Gaming Launch and Crash Diagnostic Package creation with confirmation and rollback checkpoints.
- Resource Orchestration plans when to run, delay, pause, throttle, recommend, or snapshot before maintenance so Aegis avoids optimizing at bad times.
- System Snapshotting captures startup state, services, running processes, installed driver signals, and optimization state for drift detection and rollback support.
- Reliability Learning tracks ignored recommendations, recurring instability, snapshot drift, user restores, and fix outcomes to adapt future suggestions locally.
- Plugin SDK contracts define local APIs for diagnostics, monitoring, cleanup, repair, visualization, and reporting plugins with permission and isolation metadata.
- Aegis Command Center UI now unifies device overview, live monitoring, alerts, recommendations, maintenance, automation, diagnostics, performance analytics, runtime boundaries, event bus, snapshots, and SDK status.
- Unified Device Model builds a holistic local representation of hardware, drivers, services, processes, startup entries, applications, scheduled tasks, thermal state, storage state, network state, and security state.
- Continuous System Analysis turns one-off scans into low-overhead passive intelligence with background anomaly detection, trend analysis, degradation detection, and predictive warnings.
- Insight Engine generates filtered, useful device intelligence such as boot regressions, memory pressure ownership, storage pressure forecasts, gaming degradation, thermal risk, and security drift.
- Stability Analytics tracks app crashes, hangs, driver resets, critical event patterns, service instability, unexpected shutdown signals, reliability heatmaps, and failure clusters.
- Advanced Device Profiles for gaming, streaming, editing/rendering, development workstations, laptop battery preservation, and low-resource optimization adjust recommendations, monitoring sensitivity, and automation behavior.
- Environmental Awareness detects battery constraints, thermal load, storage pressure, network limitations, external display hints, and docked laptop mode to adjust platform behavior dynamically.
- Advanced Visualization Systems define performance timelines, interactive device graphs, dependency trees, health maps, historical comparisons, and resource flow views.
- Recovery and Repair Intelligence detects failed repair patterns, validates repair flows, suggests alternate workflows, and preserves rollback paths.
- Local AI Assistant responses explain recommendations, summarize diagnostics, suggest repairs, and translate technical findings into plain English without cloud APIs.
- Developer and Technician Mode adds advanced panels for Event Viewer, ETW traces, service dependency maps, driver inventories, runtime diagnostics, and advanced logging with safety boundaries.
- Professional Plugin Ecosystem capability mapping expands support for monitoring, diagnostic, repair, visualization, and hardware integration modules.
- True platform architecture now separates UI, Core, Diagnostics, Monitoring, Automation, Repair, Plugins, and Data into independent layers with explicit ownership and dependency rules.
- Internal API Gateway stores contract-driven messages and rejects malformed cross-layer communication instead of allowing direct module coupling.
- Reliability hardening adds crash resilience, corruption resistance, failed update recovery, plugin isolation, watchdog, and state validation guard definitions.
- Dedicated SQLite data layer stores metrics, health history, logs, trend data, recommendations, repair history, device snapshots, release validation, and versioned migrations.
- Performance policy layer defines idle CPU budget, memory budget, telemetry batching, background throttling, and smart polling interval rules so Aegis does not become the performance problem.
- Security boundary layer models elevated operations, monitoring, plugin execution, UI boundaries, permission validation, signed plugin support, integrity checks, and future sandboxing.
- Testing framework includes unit, integration, failure simulation, rollback, repair validation, and performance regression scenarios with a runnable local harness.
- Documentation system now includes architecture, plugin SDK, repair workflow, troubleshooting, and user documentation.
- Release infrastructure includes channel modeling, update rollback, incremental patch planning, release validation, crash bundle support, and symbol archive readiness.
- Autonomous Maintenance Engine schedules safe maintenance, detects idle windows, avoids gaming/development/rendering workloads, queues overnight work, and never auto-deletes without explicit approval.
- Workload Awareness classifies gaming, streaming, editing/rendering, development, virtual machine, battery-saving, idle, and mixed sessions to tune monitoring intensity and scan timing.
- Dynamic Optimization Layer adapts recommendations to hardware class, workload profile, storage pressure, thermal conditions, power state, usage history, and long-term aging signals.
- System Behavior Engine tracks launch/resource/boot/idle/crash/background patterns into local behavior insights and personalized maintenance plans.
- Advanced Root Cause Analysis correlates logs, update/service signals, driver warnings, thermal events, app instability, and behavior insights before suggesting targeted repair or diagnostic workflows.
- Automation Studio models visual IF/THEN workflows such as low disk space review and gaming launch guard with confirmation and rollback checkpoints.
- Long-Term Device Health Model tracks SSD wear, thermal degradation, startup slowdown, battery wear, memory pressure growth, and driver instability trends.
- Smart Prioritization ranks highest-impact issues, urgent risks, effective optimizations, and likely instability causes instead of showing a flat cleanup checklist.
- Advanced Technician Tooling catalogs diagnostic bundles, repair script previews, timeline exports, performance captures, service dependency graphs, and hardware snapshots.
- Unified Multi-Tool Intelligence shares local context across optimizer, troubleshooter, monitoring, network diagnostics, and future utilities.
- Offline Capability Matrix validates local AI guidance, diagnostics, storage, reports, and no-cloud-required operation.

## Project Structure

```text
Smart PC Optimizer/
  src/
    Aegis.Automation/
    Aegis.Data/
    Aegis.Launcher/
      App.xaml
      MainWindow.xaml
    Aegis.Monitoring/
    Aegis.Repair/
    Aegis.Shared/
      Ecosystem/
      Storage/
    Aegis.Core/
      Analysis/
      Api/
      Architecture/
      Automation/
      Assistants/
      Baselines/
      Behavior/
      Cloud/
      CommandCenter/
      Devices/
      Diagnostics/
      Environment/
      EventBus/
      Events/
      Graph/
      Intelligence/
      Insights/
      Launcher/
      Learning/
      Maintenance/
      Notifications/
      Offline/
      Orchestration/
      Optimization/
      Profiles/
      PluginSdk/
      Recommendations/
      Reliability/
      Reports/
      Recovery/
      Rescue/
      Runtime/
      RuntimeCore/
      Scheduler/
      Security/
      Simulation/
      Snapshots/
      Stability/
      Storage/
      Technician/
      Telemetry/
      Visualization/
      Workflows/
    Aegis.UI/
      Controls/
      DesignSystem/
    Aegis.Services/
      Modules/
    Aegis.Diagnostics/
      Hardware/
    Aegis.Plugins/
      Marketplace/
      Sdk/
    AegisSmartOptimizer.Core/
      Agents/
      Contracts/
      Engine/
      Integration/
      Ipc/
      Logging/
      Rules/
      Security/
      Updates/
      Visualization/
      Workflows/
    AegisSmartOptimizer.Service/
      Program.cs
      AegisCoreWorker.cs
    AegisSmartOptimizer/
      App.xaml
      MainWindow.xaml
      Views/
      ViewModels/
      Models/
      Services/
      Data/
      Utilities/
  README.md
  docs/
  tests/
  AegisSmartOptimizer.sln
```

## Build

```powershell
dotnet build .\AegisSmartOptimizer.sln
```

## Run

```powershell
dotnet run --project .\src\AegisSmartOptimizer\AegisSmartOptimizer.csproj
```

Run the unified launcher:

```powershell
dotnet run --project .\src\Aegis.Launcher\Aegis.Launcher.csproj
```

Optional service host for development:

```powershell
dotnet run --project .\src\AegisSmartOptimizer.Service\AegisSmartOptimizer.Service.csproj
```

The service host exposes named-pipe IPC for the UI. The installer includes service binaries but does not silently install, start, or persist the service.

Some repair and backup operations require administrator rights. When permissions are missing, the app reports the failure in-app and keeps going safely.

## Local Data

Local settings, action logs, scan history, rollback records, operations SQLite logs, JSON snapshots, rotating logs, platform module state, unified telemetry, runtime status, event bus history, notification center state, reliability snapshots, automation rules and workflows, autonomous maintenance decisions, workload signals, behavior insights, dynamic optimization plans, advanced root-cause cases, automation studio workflows, long-term aging signals, smart priorities, offline capability status, orchestration decisions, system snapshots, reliability learning, plugin SDK contracts, command center data, unified device model, continuous analysis, device insights, stability analytics, environment signals, technician panels and artifacts, platform architecture contracts, internal message queue, SQLite data store, performance policies, security controls, release validation metadata, diagnostic bundles, device awareness, scheduler history, rescue definitions, marketplace catalog, and reports are stored under:

```text
%LOCALAPPDATA%\Aegis\SmartOptimizer
%LOCALAPPDATA%\Aegis\Platform
```

## Reports

Scan reports are written locally under:

```text
%LOCALAPPDATA%\Aegis\SmartOptimizer\Reports
```

The app can export scan reports as TXT, JSON, or a simple PDF.

Reliability diagnostic bundles are written locally under:

```text
%LOCALAPPDATA%\Aegis\Platform\DiagnosticBundles
```

Bundles are never uploaded by Aegis. Review them before sharing because they can include machine names, paths, event summaries, hardware state, and runtime metadata.

## Aegis Troubleshooter Handoff

System Readiness writes local JSON handoff files for other Aegis tools to consume:

```text
%LOCALAPPDATA%\Aegis\SmartOptimizer\TroubleshooterHandoff
C:\Users\<you>\Desktop\Aegis\Runtime Data\Smart PC Optimizer
C:\Users\<you>\Desktop\Aegis\Runtime Data\Aegis Automatic Troubleshooter
```

This is an offline file handoff. It does not start a background service or upload telemetry.

## Packaging

Release helpers publish the launcher, Smart PC Optimizer module, and optional service host:

```text
packaging/
  build-release.ps1
  installer/AegisSmartOptimizer.iss
  signing/README.md
updater/manifest.template.json
```

The installer script is intentionally explicit and does not add startup entries or silently install/start background services.
