# Troubleshooting

## Corrupt Data Store

Run release validation, inspect `Aegis.Data` integrity status, and rebuild from JSON snapshots if needed.

## Plugin Quarantine

Disable the plugin, preserve manifest and event evidence, and require explicit trust before re-enabling.

## Failed Update

Use the updater rollback metadata and keep previous payload information until the new version validates.

## Repair Failure

Use Repair Intelligence to select an alternate workflow and confirm rollback status before retrying.

## Autonomous Maintenance Did Not Run

Check the Autonomy tab. Aegis may delay maintenance because gaming, streaming, rendering, development, virtual machine, battery-saving, high RAM pressure, or low disk conditions are active. Approval-required cleanup decisions are expected when storage is critically low.

## Unexpected Recommendation Priority

Open Behavior and Priorities, then compare the priority source with Advanced RCA and Device Aging Signals. Phase 12 ranks issues by probable root cause, urgency, expected impact, and confirmation requirements rather than by category order.
