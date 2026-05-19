# Plugin SDK

Plugins integrate through explicit capability contracts.

## Supported Surfaces

- Monitoring modules publish bounded local telemetry or events.
- Diagnostic modules return evidence-first findings and workflows.
- Repair modules provide preview, confirmation, verification, and rollback metadata.
- Visualization modules are read-only.
- Device model and stability modules analyze existing platform state.
- Hardware integrations must be read-only unless a future trusted channel explicitly allows more.

## Security Expectations

- Signed plugin support is modeled as a release requirement.
- Untrusted local plugins must run isolated or remain disabled.
- Plugins may not request broad document-folder access.
- Elevated behavior is never silent.
