# Elite Dangerous - My Colony Needs

An in-game HUD overlay built in C# (WPF) for **Elite Dangerous**. **ED-MCN** automatically cross-references the commodities currently available on your docked starport's market with the resource requirements of your ongoing colonization projects, helping you optimize your hauling runs without leaving the cockpit.

## Features

* **Real-Time Market Matching:** Instantly highlights commodities sold at your current station that are required by your colonies.
* **Non-Intrusive In-Game Overlay:** Designed to blend cleanly into your HUD while flying or browsing the Commodities Market.
* **Automatic Journal Parsing:** Reads Elite Dangerous player journal and `Market.json` files locally—no manual data entry required.
* **Colony Progress Tracking:** Keep an eye on remaining resource quantities needed across your active construction sites.

## Prerequisites

* **Elite Dangerous** (PC - Windows 10/11)
* Game running in **Borderless** or **Windowed** mode (required for the overlay to render on top of the game).
* *(Note: If you use the lightweight installer instead of the self-contained portable version, the **.NET Desktop Runtime** may be required—the installer will prompt you automatically if missing).*

## Installation

> *Releases coming soon on the [Releases page](../../releases).*

Once available, you will be able to choose between two versions:

1. **Standard Installer (Recommended):**
   * Download `ED-MCN-Setup-x.x.x.exe` from the latest release.
   * Run the installer and follow the on-screen instructions (adds Start Menu shortcuts and clean uninstallation).
2. **Portable Version (Self-Contained):**
   * Download `ED-MCN-Portable-x.x.x.zip` from the latest release.
   * Extract the archive to any folder of your choice (e.g., `C:\Games\ED-MCN\`).
   * Run `ED-MCN.exe` directly—no installation or external runtime required.

## Usage

1. Launch **ED-MCN** before or during your Elite Dangerous session.
2. Dock at any starport and open the **Commodities Market** (this triggers the game to update local market data).
3. Check the overlay to see which listed commodities are needed for your colonies and in what quantities.

## Contributing

Contributions, issues, and feature requests are welcome! Feel free to check the [issues page](../../issues) if you want to report a bug or suggest an improvement.

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

---
*Disclaimer: ED-MCN is a third-party fan-made tool and is not affiliated with Frontier Developments.*
