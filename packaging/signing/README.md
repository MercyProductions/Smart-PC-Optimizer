# Signed Build Support Placeholder

Production releases should be Authenticode signed after publishing and before installer creation.

Expected future flow:

```powershell
signtool sign /fd SHA256 /tr http://timestamp.digicert.com /td SHA256 /a .\publish\win-x64\AegisSmartOptimizer.exe
```

Do not check private certificates, PFX files, passwords, or token metadata into the repository.
