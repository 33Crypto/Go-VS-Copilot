# Lockcode tooling in VS Code

This repository remains a C# Azure Table Storage sample. The workspace configuration adds VS Code tasks that use the Go tools from `33Crypto/Lockcode`; it does not replace or migrate the C# project.

Install/build the Lockcode tools from an authorized checkout of `33Crypto/Lockcode`, then ensure `go-lock33id` and `lockcode-lint` are on `PATH`. In VS Code, run **Terminal → Run Task** and select:

- **Lockcode: list confirmed commands** to print the command catalog.
- **Lockcode: validate #Go(tool)** to check command syntax.
- **Lockcode: lint workspace** to run Lockcode lint checks.

`Lockcode/AdbBridgeClient.cs` is the C# process client for the `adb-bridge` executable. Construct it with the path to the executable and call `GetDevices()`; it sends the JSON-lines `status` request and returns device state without invoking an ADB shell command:

```csharp
var client = new AdbBridgeClient(@"C:\tools\adb-bridge.exe");
var devices = client.GetDevices();
```

The recommended extensions cover C#, Go formatting, and viewing hexadecimal files. These editor recommendations and tasks do not establish repository or device permissions.
