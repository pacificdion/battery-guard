# Security

## Reporting a problem

Please report security problems privately: on GitHub, open **Security → Report a vulnerability** for this repository. Don't open a public issue for them. You'll get an answer as soon as possible, and credit if you'd like it.

## How Battery Guard is built to be safe

- **No network, no backdoors.** Neither program connects to the internet or listens for connections, and there's no remote control of any kind. "Send logs" only makes a file; the user chooses whether to attach it to a GitHub issue. The file is encrypted so only the developer can read it, and user names are removed first.
- **Least privilege.** The service runs as SYSTEM because it has to hibernate the PC and set power options for every user. The tray app runs as each signed-in user. Users can only ask the service for things through a folder where they can create files (`inbox\`). The service reads those requests without following links, only from ordinary files with a single name, and ignores anything else. Requests can change the everyday settings, but never test mode or the battery's cell count.
- **Locked-down data.** `C:\ProgramData\BatteryGuard` belongs to Administrators. If that folder (or a link with its name) existed before installation and wasn't owned by administrators, the installer moves it aside instead of using it. Links inside are never followed.
- **No command-line tricks.** The installer uses Windows' own APIs for the service, permissions and processes. The service path is quoted. The only tools it runs are Microsoft's `ngen` and `powercfg`.
- **Safe writes.** Learned data is forced to disk with a backup copy, so a power cut can't wipe it.
- **Nothing to the battery hardware.** It only reads the battery. The optional firmware charge limit (Dell, ASUS; experimental, off unless turned on) uses the maker's documented WMI settings, never the embedded controller, and is undone by turning it off or uninstalling.
- **Checked builds.** Every release is built on GitHub from the published source and comes with a signed build-provenance attestation. CodeQL scans the code on every change.
