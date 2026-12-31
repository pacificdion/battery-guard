<p align="center">
  <img src="docs/images/icon.png" width="96" alt="Battery Guard icon">
</p>

<h1 align="center">Battery Guard</h1>

<p align="center">
  <b>Keeps a Windows laptop with a faulty battery gauge running until the battery is really empty, then hibernates safely, with warnings first.</b><br>
  Shows the real charge, the voltage, and every charge in a clear, interactive history.
</p>

<p align="center">
  <a href="https://github.com/pacificdion/battery-guard/releases/latest"><img src="https://img.shields.io/github/v/release/pacificdion/battery-guard?label=download&color=22c55e" alt="Latest release"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-GPL--3.0-blue" alt="GPL-3.0 license"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6" alt="Windows 10 and 11">
  <img src="https://img.shields.io/badge/size-550%20KB-lightgrey" alt="Installer size">
</p>

<p align="center">
  <a href="https://github.com/pacificdion/battery-guard/releases/download/v2.2/BatteryGuard-Setup-2.2.exe"><b>&#11015; Download BatteryGuard-Setup-2.2.exe</b></a>
  &nbsp;·&nbsp; <a href="#install">How to install</a>
  &nbsp;·&nbsp; <a href="#uninstall">Uninstall</a>
  &nbsp;·&nbsp; <a href="https://github.com/pacificdion/battery-guard/issues">Report a problem</a>
</p>

> [!NOTE]
> **New since 2.0:** Battery Guard [learns your battery's real range](#learning-your-battery): on a new PC, the first time the battery runs all the way down, it lets the laptop **switch itself off** to find where the battery really gives out. Clicking the tray icon opens a [power mode flyout](#using-battery-guard). See the [changelog](CHANGELOG.md).

---

## Contents

- [The problem it solves](#the-problem-it-solves)
- [What it does](#what-it-does)
- [Screenshots](#screenshots)
- [Requirements](#requirements)
- [Install](#install)
- [Using Battery Guard](#using-battery-guard)
- [Learning your battery](#learning-your-battery)
- [Settings](#settings)
- [How it works](#how-it-works)
- [Where things are stored](#where-things-are-stored)
- [Uninstall](#uninstall)
- [Build it yourself](#build-it-yourself)
- [Troubleshooting](#troubleshooting)
- [Safety and privacy](#safety-and-privacy)
- [Support Battery Guard](#support-battery-guard)
- [License](#license)

## The problem it solves

Many replacement (aftermarket) laptop batteries have a **wrong charge gauge**. The battery itself is fine, but its chip thinks it holds far less than it does, for example 4 Wh instead of 34 Wh. Windows trusts that chip, so:

- it shows **0% and "critical battery" about 25 minutes after unplugging**, while most of the charge is still there;
- it **hibernates or shuts down hours too early**;
- Battery Saver switches itself on almost immediately;
- the charger often **stops early**, because the battery tells it it's already full.

Battery Guard ignores the wrong percentage and watches the **battery's real voltage** instead.

## What it does

- **Learns your battery's real range, on its own.** On a new PC it doesn't hibernate until the battery has run all the way down once: the laptop switches itself off when the battery gives out. From that run it sets the battery's **minimum voltage** (where it really gives out) and **maximum voltage** (where the charger stops), and how long a full charge lasts with your use. Nothing to do but use and charge it as usual. See [Learning your battery](#learning-your-battery).
- **Runs until the battery is really empty.** It switches off Windows' early "critical battery" action and decides by the voltage of each cell.
- **Warns you, then hibernates safely.** A notice comes about 5 minutes before empty, then a 60-second countdown, then the laptop hibernates so your open work is kept. One "+2 min" postpone is allowed, and plugging in cancels it.
- **Shows the real charge** in the tray as a battery icon with the percentage inside, and in a dashboard with time left, voltage, charge power and what Windows wrongly claims.
- **Learns your battery.** Every run-down and every full charge makes the percentage and time-left more accurate.
- **Detects a charger that stops early**, predicts when a charge will stop short, and tells you when the next full charge is possible. It only does this on PCs where it has actually seen the charger stop early.
- **Keeps a complete history**: an interactive chart (hover, zoom, drag), every charge with how long it took and how it ended, and a full CSV log.
- **Works for every user on the PC**, on the lock screen and with nobody signed in. It runs as a small Windows service.
- **Light**: the service uses about 2–3 MB of memory, the tray app about 12 MB and well under a second of CPU per hour. It has no internet access and no telemetry.

## Screenshots

| Dashboard | History |
|---|---|
| <img src="docs/images/dashboard.png" width="330" alt="Dashboard: real charge, time left, voltage, last 4 hours"> | <img src="docs/images/history.png" width="560" alt="History: interactive chart and every charge"> |

**Tray icon** (charging · full · on battery · low · plugged in but not charging · hibernating soon):

<img src="docs/images/tray-icons.png" width="560" alt="Tray icon states">

| Installer | Done | A notice |
|---|---|---|
| <img src="docs/images/setup-install.png" width="300" alt="Installer"> | <img src="docs/images/setup-done.png" width="300" alt="Installer finished"> | <img src="docs/images/notice.png" width="300" alt="Notice: plug in the charger now"> |

## Requirements

- A **laptop** running **Windows 10 or 11** (Windows 7 and 8.1 should work but are untested).
- **.NET Framework 4.x**, which is built into Windows 10 and 11. Older Windows: [download .NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48).
- **Administrator rights once**, to install.
- **Hibernation** available. The installer turns it on if it's off. On PCs that can't hibernate, Battery Guard shuts down safely instead.

Tested on a Dell Inspiron 5521 (Windows 10 22H2) with a 3-cell aftermarket battery.

## Install

1. **Download** [`BatteryGuard-Setup-2.2.exe`](https://github.com/pacificdion/battery-guard/releases/download/v2.2/BatteryGuard-Setup-2.2.exe) from the [latest release](https://github.com/pacificdion/battery-guard/releases/latest).
2. **Run it.** The installer isn't code-signed, so Windows SmartScreen may say *"Windows protected your PC"*. Click **More info** → **Run anyway**.
3. Click **Yes** on the administrator (UAC) prompt.
4. Check the short summary (battery found, hibernation available) and click **Install**. It takes a few seconds.
5. Click **Open Battery Guard**. From now on its battery icon sits next to the clock for every user. If you can't see it, click the **^** arrow and drag it onto the taskbar.
6. **It learns your battery on its own**: until the battery has run all the way down once, it won't hibernate, so the laptop will **switch itself off** when the battery gives out. ⚠️ **Save your work often** until then (it warns you near the end). Details: [Learning your battery](#learning-your-battery).

**Optional: check the download.** In PowerShell, run:

```powershell
Get-FileHash "$env:USERPROFILE\Downloads\BatteryGuard-Setup-2.2.exe" -Algorithm SHA256
```

The hash should match the SHA-256 listed in the [release notes](https://github.com/pacificdion/battery-guard/releases/latest).

**Silent install** (for scripts or several PCs), from an administrator prompt:

```powershell
.\BatteryGuard-Setup-2.2.exe /S
```

**Updating:** run a newer setup file. Settings, history and everything it has learned are kept. After updating from 2.0, protection carries on as before; to learn the battery's real range, choose **Settings → Learn my battery**.

## Using Battery Guard

| | |
|---|---|
| **Tray icon** | The real charge inside a battery. Green: charging or full. White: on battery. Red: 20% or less, or hibernating soon. Amber: plugged in but not charging. A "–": the service isn't running. Hover for the voltage and time left. Right-click for the menu. |
| **Flyout** | Click the tray icon: a small panel above the taskbar shows the real charge and time left, and Windows' **power mode** slider: *Battery saver* (on battery), *Better battery*, *Better performance*, *Best performance*. Drag or click the slider, or use the arrow keys. *Battery Guard* opens the dashboard; *Power & sleep* opens Windows' settings. It follows the taskbar's light or dark colour. Power modes need Windows' Balanced plan; on another plan it offers to switch. |
| **Dashboard** | Real charge (with its accuracy), time left at the current use, voltage per pack and per cell, what Windows claims, the last 4 hours, and advice on what to do now. Click the chart for the full history. |
| **History** | Choose 4 hours to Everything. **Hover** for the details at any moment, **scroll** to zoom, **drag** to move, **double-click** to go back. Hatched areas mean asleep or off. Click a charge in the list to jump to it. |
| **Battery log** | Opens a copy of the full CSV log, one line every 10–60 seconds, in Excel or any editor. |
| **Warnings** | About 5 minutes before empty: a notice. At about 1 minute: a countdown, then hibernation. Plug in at any time to cancel. |
| **Charging guide** | Only on PCs whose charger stops early: it says when a charge will stop short, how long to wait, and when to unplug and plug in for a full charge. |

You can also open the dashboard from **Start menu → Battery Guard**.

## Learning your battery

A faulty gauge says nothing useful about where a battery really ends. So Battery Guard measures it, **on its own**, on every PC it's installed on (and again if you choose **Settings → Learn my battery**). Learning is two steps, and then it's over:

1. **A full run-down.** Until the battery has run all the way down once, Battery Guard doesn't hibernate; the laptop switches itself off when the battery gives out.
2. **A full charge.** Protection is back at once with the newly learned limit; learning ends by itself the first time it charges to full.

Once a battery has been learned, it's never learned again unless you ask (even if a power cut damages the saved curve: the learned limit is kept, and the curve is restored from its backup copy).

- **During step 1, Battery Guard doesn't hibernate.** When the battery gives out, the laptop **switches itself off**: usually a real power cut. On some laptops the firmware shuts Windows down or hibernates it at that point instead, and that counts too. **Save your work often** until then. A notice warns you when the end is near.
- Nothing to follow: use and charge the laptop as usual. Every run on battery is recorded a minute at a time, so the power cut loses nothing (and if that record is lost, the run is rebuilt from the battery log). Plugging in just pauses the run; sleeping, restarts and updates don't spoil it.
- At the next start-up it reads where the battery gave out: the lowest voltage logged at the end of the run. That is its **minimum voltage**, and it learns how long the battery lasted with your typical use.
- The **maximum voltage** is taken the first time it's unplugged after the charger has finished, at whatever level the charger stops (with a faulty gauge, often short of 100%). The real **capacity** is measured at the next charge.

Afterwards Battery Guard hibernates **just above where this battery really gives out**, leaving enough time for the countdown and for hibernating, and never below 3.30 V per cell. The percentage and time left are then measured, not estimated. **Settings → Hibernate at** shows the learned limit.

A run that started low (after plugging in briefly near the end, say) still sets the minimum voltage; how long a full charge lasts is then learned from the next long run. A power cut while the battery still had plenty left, a shutdown from the Start menu, or the service restarting doesn't end the learning. Don't leave the battery empty afterwards; plug it in.

## Settings

Open the dashboard and click **Settings**. These apply to every user on the PC, except *Show the tray icon*.

| Setting | Default | What it means |
|---|---|---|
| Battery protection | On | Off gives control back to Windows' own (wrong) battery rules. |
| Hibernate at | Learned limit | Set by learning your battery: just above where it really gives out (after updating from 2.0, your earlier setting stays until it has learned). Or choose *Extra safe* 3.55 V · *Balanced* 3.50 V · *Longest runtime* 3.42 V. |
| Warn me | 5 min | How long before hibernating the warning appears (1–30). |
| Countdown | 60 s | How long the countdown stays on screen (15–300). |
| Allow one "+2 min" | On | One postpone during the countdown. |
| Hide Windows' warnings | On | Windows' low-battery pop-ups are wrong for these batteries. |
| Show the tray icon | On | Per user. Protection stays on either way. |
| Stop charging at | 80% | Charging a lithium battery only to about 80% makes it last more years. Windows can't stop a charger by itself, so at the limit Battery Guard tells you to unplug, once per charge. *Off* charges to full. Learning's full charge is never interrupted. |
| Let the laptop stop charging there | Off | Shown only on laptops whose firmware offers a charge limit (Dell's BIOS setting, ASUS's battery-health limit). Battery Guard then sets the firmware's own limit, so it stops charging there by itself. **Experimental**; turning it off or uninstalling puts the firmware back as it was. |
| Speak when charging stops early | Off | Per user. A natural female voice says *"Charging stopped early."* (A short clip built into the app, made with the open-source [Kokoro](https://huggingface.co/hexgrad/Kokoro-82M) voice, Apache-2.0. It works offline.) |
| Learn my battery | – | Learns the battery again ([how](#learning-your-battery)): a full run-down from the **next** run on battery (never an earlier one), then a full charge. Pressed while plugged in, the next unplug starts it. Pressed on battery, that run stays protected, and the run after the next charge is the one learned. During the run-down it doesn't hibernate. During learning this button says **Stop learning**. |

If the battery ever cuts out before the safety limit, Battery Guard notices at the next start-up and raises the limit by itself.

## How it works

- **Voltage, not the gauge.** It reads the battery's voltage straight from the Windows battery driver every 10 seconds on battery, every second during a countdown, and less often on the charger. It compares the median voltage per cell with the safety limit, and hibernation is decided by voltage alone.
- **A learned "time left" curve.** The percentage and time left come from a curve of "minutes of normal use left" against voltage. The learning run replaces it with what was actually measured on your battery: every voltage the run passed through, and how long the laptop kept going from there. Every later run down to the limit refines it. While charging it counts the energy going in, using the charge power, which these batteries do report correctly.
- **A charger that stops early.** If the charger stops while the real charge is low but the battery reports itself full, Battery Guard records it. From then on it predicts each charge and learns what a full charge needs on that PC. On the battery it was developed on, that was about 9.5 hours since the previous charge and a little energy used.
- **A Windows service, not a scheduled task.** Windows turns Battery Saver on early when the gauge is wrong, and while Battery Saver is on, Task Scheduler holds back background tasks. A service always runs. It starts at boot, Windows restarts it within seconds if it ever fails, and it saves everything before Windows shuts down.
- **Two small programs.** `BatteryGuardCore.exe` is the service (SYSTEM). `BatteryGuard.exe` is the tray app, one per signed-in user. The service starts the tray apps and writes `status.ini`. The tray apps react to it instantly and send requests through a locked-down inbox folder.

## Where things are stored

| Location | What's there |
|---|---|
| `C:\Program Files\BatteryGuard\` | The programs and `uninstall.exe` |
| `C:\ProgramData\BatteryGuard\settings.ini` | Settings |
| `C:\ProgramData\BatteryGuard\battery-log.csv` | Every reading: `time_utc, on_ac, charging, charge_state, pack_mv, rate_mw, cell_mv, battery_gauge_mwh, windows_pct, pct, curve_pct, minutes_left, speed, phase, event` |
| `C:\ProgramData\BatteryGuard\log.txt` | Events: charger in or out, sleep and wake, charges, warnings, what it learned, Windows' own power events |
| `C:\ProgramData\BatteryGuard\archive\` | Older logs, compressed. Nothing is ever deleted. |
| `C:\ProgramData\BatteryGuard\gauge.ini`, `state.ini` | What it has learned |
| `C:\ProgramData\BatteryGuard\setup.log` | What the installer did |
| Service **Battery Guard** (`BatteryGuard`) | Shown in `services.msc` |

Only the service and administrators can change the data folder; users can read it.

## Uninstall

> **Plug in the charger first.** After uninstalling, Windows uses its own (wrong) gauge again. If it thinks the battery is nearly empty, it hibernates straight away.

- **Settings → Apps → Apps & features → Battery Guard → Uninstall**, or
- run `C:\Program Files\BatteryGuard\uninstall.exe --uninstall`.

You can choose to keep or delete the history and logs. Windows' own low-battery rules are restored: hibernate at 5%, notifications on.

Silent uninstall, from an administrator prompt (add `--remove-data` to delete the history too):

```powershell
& "C:\Program Files\BatteryGuard\uninstall.exe" --uninstall --quiet
```

## Build it yourself

You don't need Visual Studio: it builds with the C# compiler that comes with Windows.

```powershell
git clone https://github.com/pacificdion/battery-guard.git
cd battery-guard
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

The result is `dist\BatteryGuard-Setup-2.2.exe`. The build draws the icon, compiles the service, the tray app and the installer, embeds both programs in the installer, and checks that no build paths end up in the files.

| File | What it is |
|---|---|
| [`Core.cs`](Core.cs) | The service: battery reading, protection, hibernation, charging tracker, logs |
| [`Gauge.cs`](Gauge.cs) | The learning fuel gauge (percentage, time left, time to full) |
| [`Agent.cs`](Agent.cs) | The tray app: icon, dashboard, history chart, notices, countdown, settings |
| [`Flyout.cs`](Flyout.cs) | The tray icon's flyout and Windows' power modes |
| [`sounds/`](sounds) | The voice alert clip (made with Kokoro, Apache-2.0) |
| [`UI.cs`](UI.cs) | Shared look: colours (light/dark), fonts, buttons, logo |
| [`Common.cs`](Common.cs) | Shared by all: paths, settings, status, logs, inbox |
| [`Setup.cs`](Setup.cs) | The installer and uninstaller |
| [`SetupSystem.cs`](SetupSystem.cs) | The installer's service registration and data-folder permissions (Windows APIs) |
| [`ChargeControl.cs`](ChargeControl.cs) | The firmware charge limit on laptops that offer one (experimental) |
| [`LogExport.cs`](LogExport.cs) | "Send logs to the developer": the encrypted logs file |
| [`AssemblyInfo.cs`](AssemblyInfo.cs) | Version and author |
| [`tools/MakeIcon.cs`](tools/MakeIcon.cs) | Draws the icon at every size |
| [`tools/LogTool.cs`](tools/LogTool.cs) | The developer's tool for the logs key and for opening logs files |
| [`.github/workflows`](.github/workflows) | Builds and tests on GitHub; releases built there with provenance attestation; CodeQL |
| [`build.ps1`](build.ps1) | The build |
| [`tests/Scenarios.cs`](tests/Scenarios.cs) | Scenario tests: the real service code against a simulated battery and charger |

**Testing without touching your PC:** run the service in a test folder with `BatteryGuardCore.exe --data C:\Temp\bgtest`. Put `DryRun=1` in that folder's `settings.ini` so it never changes power settings or hibernates. Then run `BatteryGuard.exe --data C:\Temp\bgtest --show` to see it.

**Scenario tests:** `powershell -ExecutionPolicy Bypass -File .\tests\run-tests.ps1` runs the real service code against a simulated laptop battery, charger and clock, fast-forwarded. It covers 32 situations: a new install, chargers that stop early, power cuts, the laptop switching or hibernating itself off, sleep, restarts, updates, upgrades from older versions, light and heavy use, learning the battery in its two steps, a saved file emptied by a power cut, the charge limit, requests a user mustn't be able to make, and switching on while charging from empty. They also run on GitHub for every change.

## Troubleshooting

| Problem | What to do |
|---|---|
| The laptop switched off suddenly | While it's learning the battery, that's expected: it's how Battery Guard finds the battery's real limit. Plug in and start it; it learns from that run. Outside learning, it learns from the power cut and hibernates earlier next time. |
| *"Windows protected your PC"* | The installer isn't code-signed. Click **More info → Run anyway**. You can check the SHA-256 first ([see Install](#install)). |
| Tray icon shows "–" or the dashboard says *service isn't running* | Windows restarts it within seconds. If it stays, open `services.msc`, find **Battery Guard** and click Start, or restart the PC. |
| No tray icon | Click the **^** next to the clock. If it was hidden in Settings, open **Start menu → Battery Guard → Settings → Show the tray icon**. |
| *"Hibernation is turned off"* in the log | Run `powercfg /hibernate on` as administrator ([powercfg docs](https://learn.microsoft.com/windows-hardware/design/device-experiences/powercfg-command-line-options)), or run the installer again. |
| Percentage looks off after a heavy-use stretch | Voltage drops under heavy load. It settles within minutes, and the gauge gets more accurate with every run-down and full charge. |
| The charger keeps stopping early | Follow the charging guide on the dashboard. History shows how long each charge waited before it started (green = long enough). |
| Something else | Right-click the tray icon → **Send logs to the developer…**. It makes one encrypted file (only the developer can read it; user names are removed) that you attach to a [GitHub issue](https://github.com/pacificdion/battery-guard/issues/new?template=send-logs.yml). Entirely up to you: nothing is ever sent by itself. |

## Safety and privacy

- Battery Guard **only reads** the battery. It never writes to the battery, the charger or the embedded controller, and it installs no drivers. (The optional, experimental firmware charge limit uses the laptop maker's own documented settings.)
- It changes only Windows' own power-plan settings (critical battery action and low-battery notifications), and the uninstaller restores them.
- A lithium-ion battery that is **swollen, hot or damaged must be replaced**. No software makes it safe.
- No network access, no telemetry, no accounts, no backdoors. Everything stays on your PC unless you choose to send logs.
- **Check the download yourself:** every release is built on GitHub from this source, with a signed attestation: `gh attestation verify BatteryGuard-Setup-<version>.exe --repo pacificdion/battery-guard`. How it's kept safe, and how to report a problem privately: [SECURITY.md](SECURITY.md).
- Provided **as is, without warranty**; see the license.

## Support Battery Guard

Battery Guard is free and open source, and it always will be. Star the repository, [report a problem](https://github.com/pacificdion/battery-guard/issues), or tell someone whose laptop battery dies at "0%".

## License

Copyright © 2026 **Dion Fabian**.

Battery Guard is free software: you can redistribute it and/or modify it under the terms of the [GNU General Public License v3.0](LICENSE). It is distributed in the hope that it will be useful, but **without any warranty**. This covers every version, including 2.1.3, which was first published with a different license. The license is also installed as `C:\Program Files\BatteryGuard\LICENSE.txt`.

The voice clip was made with [Kokoro](https://huggingface.co/hexgrad/Kokoro-82M) (Apache-2.0).
