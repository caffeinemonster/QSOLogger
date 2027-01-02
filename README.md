# QSO Logger

A QSO logging application and ADIF radio data display & analysis tool.

QSO Logger is a basic QSO logging application that lets you import and modify ADIF
data from other logs and logging applications. It combines a number of useful display
configurations for radio operators who want a graphical overview of their data, logs
and contacts.

The build ethos for this project has been:

- **Human readable, well commented code**
- **Efficiency**
- **Locally stored data**, so the app can be used without an internet connection

Plenty of features are planned for future releases, but it currently feels stable
enough for testing.

INSTALL INSTRUCTIONS FURTHER DOWN THE PAGE.

---

## Screenshots

![QSOLogger main menu](docs/images/mainmenu.png)
*QSOLogger main menu*

![QSO browser / editor STABLE 0.2.17](docs/images/browser.png)
*QSO browser / editor*

![QSO browser / editor STABLE 0.2.17](docs/images/worldview.png)
*World view*

![QSO browser / editor STABLE 0.2.17](docs/images/worldviewzoom.png)
*World view zoomed*

![QSOLogger displaying real qrz adif data](docs/images/qrz.png)
*Real world QRZ ADIF file display*

---

## Installation

**Latest stable: `QsoLogger-0.2.17-x64.msi`**

1. Click this link [QsoLogger-0.2.17-x64.msi](https://github.com/caffeinemonster/QSOLogger/blob/main/Installer/QsoLogger-0.2.17-x64.msi)
2. Click the download icon at the top of the page (Download raw file) and save the file.
3. Run the .msi file to install or upgrade.

**First run (new installs only)**

- Set your callsign & Maidenhead grid square in Settings
- Import your ADIF log via Contact browser -> File -> Import ADIF
- No import? Start a new log book, log contacts in the QSO browser
- Switch to World View to see your contacts on the 3D globe
- Export you ADIF file for upload to QRZ via QSO browser -> File -> Export ADIF
- Upload to QRZ via Logbook -> Settings -> Upload an ADI file ...

### Upgrade instructions ...

If you already have a previous version of the application installed, follow the above steps to download the .msi installer, ensure all instances of the application are closed and run the installer to start the upgrade process. 

### Test / unstable builds

Want to try features between stable releases? Grab the latest test build:

Main changes were to display cards design and altering logic of displayed / pinned cards.

[QsoLogger-0.2.31-x64.msi (Test build)](Installer/Test/QsoLogger-0.2.31-x64.msi)

To install the test version, click the above link, download the file using the download icon in the toolbar (Download raw file) save the file somewhere and run the .msi file to install or upgrade.

Main differences between 0.2.17 and 0.2.31:

The development trajectory from 0.2.17 through to the latest release has been defined by two clear priorities: refining the user interface and dramatically expanding satellite tracking capabilities. On the UI side, the interface shifted from text-heavy controls to a cleaner, symbol-based toolbar, while unified card designs consolidated contacts, satellites, countries, and alerts into a single consistent view. Screenshot functionality was added with options to save directly to a folder or copy to the clipboard, and the application gained an About screen, version information across all windows, and a random theme option for startup. On the satellite front, the work has been particularly impressive — live telemetry cards now display sky plots, pass times, and Doppler data, while incoming satellites light up their entire orbits with countdown timers. The World view zoom extends to 20x for local VHF/UHF work, in-range orbit stretches are highlighted when satellites reach alert range, and users can pin satellite cards for the duration of a pass. With every satellite frequency now displayed, neater flag rendering, and a full-screen button, the application feels polished and nearly complete.

## Rough overview ...

QSO Logger is a lightweight, offline-first contact logging application designed for amateur radio operators who want a focused tool for post-QSO analysis and visualisation rather than heavy rig control or contesting. Built with a "human-first" ethos, it features readable, well-commented code and stores all data in a single, portable SQLite file that can be easily backed up, exported to ADIF/CSV, or inspected with any standard tool. The application is fully open source under the MIT Licence, meaning it is completely free to use with no subscriptions, hidden fees, or internet connection required. While it lacks the complexity of loggers like N1MM or Log4OM, it makes up for this with an interactive 3D World view that plots contacts with colour-coded signal paths, satellite telemetry, and space weather data. Recent updates have significantly expanded these capabilities, introducing live telemetry cards with sky plots and Doppler data, unified contact and alert cards, and enhanced satellite tracking where incoming orbits light up with countdown timers. The interface has also been refined with a cleaner, symbol-based toolbar, screenshot functionality, and 20x zoom for local VHF/UHF work, making it ideal for casual operators looking for a simple, visually rich way to track contacts, explore global propagation, and monitor satellite passes without the setup overhead of heavier alternatives.

> Test builds may contain bugs. Not recommended for your primary log.

All installers (current and old): [Installer folder](https://github.com/caffeinemonster/QSOLogger/tree/main/Installer)

---

## Themes

| Cyberpunk Neon | Field Camouflage | Technical Colours |
|:---:|:---:|:---:|
| [![Main Menu](docs/images/thememainmenucyberpunkneon.png)](docs/images/thememainmenucyberpunkneon.png) | [![Main Menu](docs/images/thememainmenufieldcamouflage.png)](docs/images/thememainmenufieldcamouflage.png) | [![Main Menu](docs/images/thememainmenutechnicalcolours.png)](docs/images/thememainmenutechnicalcolours.png) |
| [![Browser](docs/images/themebrowsercyberpunkneon.png)](docs/images/themebrowsercyberpunkneon.png) | [![Browser](docs/images/themebrowserfieldcamouflage.png)](docs/images/themebrowserfieldcamouflage.png) | [![Browser](docs/images/themebrowsertechnicalcolours.png)](docs/images/themebrowsertechnicalcolours.png) |
| [![World View Zoom](docs/images/themeworldviewzoomcyberpunkneon.png)](docs/images/themeworldviewzoomcyberpunkneon.png) | [![World View Zoom](docs/images/themeworldviewzoomfieldcamouflage.png)](docs/images/themeworldviewzoomfieldcamouflage.png) | [![World View Zoom](docs/images/themeworldviewzoomtechnicalcolours.png)](docs/images/themeworldviewzoomtechnicalcolours.png) |
| [![World View](docs/images/themeworldviewcyberpunkneon.png)](docs/images/themeworldviewcyberpunkneon.png) | [![World View](docs/images/themeworldviewfieldcamouflage.png)](docs/images/themeworldviewfieldcamouflage.png) | [![World View](docs/images/themeworldviewtechnicalcolours.png)](docs/images/themeworldviewtechnicalcolours.png) |

---

## Features Overview

- **QSO Browser** — a place to edit contacts and log QSO calls
- **Contact editor** — allows editing of contact data
- **World view** — an interactive, statistical mapped display of your data and contacts plotted on a 3D globe

---

## Who would use this?

QSOLogger is completely free to use under the MIT License, meaning you can use it however you wish without any cost, restrictions, or subscriptions. There is nothing to buy, nothing to subscribe to, and no hidden fees. The software is open-source, so you can inspect the code, modify it, and share it freely. This makes it an accessible tool for any amateur radio operator, regardless of budget.

You would use QSOLogger if you want a simple, offline-first QSO logger that focuses on visualisation rather than complex features. It is ideal for casual operators who want to log contacts and see them plotted on an interactive 3D globe with colour-coded signal reports, signal paths, and distance labels. Unlike heavy-weight loggers like N1MM or Log4OM, QSOLogger requires no setup, no rig control, and no internet connection. It is best used as a lightweight companion tool for post-QSO analysis and visualisation, not as a primary contest or rig control logger.

---

## Changelog

> **0.1.0 → 0.2.17:** From a bare-bones contact logger with a world view and
> ADIF import, to a full instrument: five themes, full-screen globe, lat/lon
> positioning, satellite range alerts, per-station RST meters, and an MSI
> installer.

### 0.2.x

<!-- 0.2.17 — Major: Satellite range alerts -->
#### 0.2.17
- **Satellite range alerts** — sound and pop-up when a satellite comes into range.

<!-- 0.2.16 — Fix: Band key overlap -->
#### 0.2.16
- Fixed band key overlapping other readouts at large font sizes.

<!-- 0.2.15 — Fix: Button clarity -->
#### 0.2.15
- Clearer world view buttons, menus and hover states in every theme.

<!-- 0.2.14 — Major: High-contrast themes -->
#### 0.2.14
- **High contrast dark and light themes.**
- Signal colours darkened on light backgrounds.

<!-- 0.2.13 — Major: Cyberpunk neon theme -->
#### 0.2.13
- **Cyberpunk neon theme** with matching icons and world view colours.

<!-- 0.2.12 — Major: RST meter styles + Field theme -->
#### 0.2.12
- **Per-RST-meter style selection.**
- **Field camouflage theme.**

<!-- 0.2.11 — Major: Technical colours rework -->
#### 0.2.11
- **Technical colours reworked:** needle S-meter, radar bearing scale, equipment colours.
- Toolbar tips at the bottom; optional toolbar in full screen.

<!-- 0.2.10 — Major: Per-theme world view colours -->
#### 0.2.10
- **Each theme has its own world view colours.**
- Toolbar tips now appear on the globe, clear of the buttons.

<!-- 0.2.9 — Major: Technical colours theme -->
#### 0.2.9
- **Technical colours theme** with dial icons and a scaled signal meter.

<!-- 0.2.8 — Major: Full-screen world view -->
#### 0.2.8
- **Full-screen World view:** Alt + Enter to enter, Esc to leave.

<!-- 0.2.7 — Major: Latitude/longitude -->
#### 0.2.7
- **Latitude and longitude** for your station and contacts, used ahead of grid squares.

<!-- 0.2.6 — Major: Installer build -->
#### 0.2.6
- **MSI and setup.exe installer builds.**

<!-- 0.2.5 — Feature: Distance labels -->
#### 0.2.5
- Contact labels can show **distance**.

<!-- 0.2.4 — Feature: Lat/lon layer -->
#### 0.2.4
- **Latitude and longitude layer** that gains detail as you zoom.

<!-- 0.2.3 — Feature: Radar sweep + ring scaling -->
#### 0.2.3
- **Radar sweep** that pings each contact.
- Rings now reach your furthest contact.

<!-- 0.2.2 — Feature: SatNOGS frequency download -->
#### 0.2.2
- **Download satellite frequencies from SatNOGS DB**; choose which to show.

<!-- 0.2.1 — Major: Backup + satellite selection -->
#### 0.2.1
- **Restore from backup** plus automatic daily backups.
- Choose your satellites; hover a country name for its card.
- Fixed folder for custom icons, with a sample set.

<!-- 0.2.0 — Major: Lookup manager + data streams -->
#### 0.2.0
- **Lookup manager** in Settings, with new rig and antenna lists.
- **Two-way data streams** coloured by band, sized by power.
- Installer build for testers.

### 0.1.x

<!-- 0.1.19 — Fix: Icon persistence -->
#### 0.1.19
- Chosen icon sets persist across theme changes.
- Contact cards on the start screen are now opt-in.

<!-- 0.1.18 — Major: Redesigned contact cards -->
#### 0.1.18
- **Redesigned contact cards** with an Edit button (switchable).
- Browser keeps the last saved contact selected.

<!-- 0.1.17 — Major: Pop-up contact cards -->
#### 0.1.17
- **Pop-up contact cards** in the world view.
- Fixed a crash when applying a theme.

<!-- 0.1.16 — Fix: Settings layout -->
#### 0.1.16
- Grouped appearance settings, instant Apply, tidier start screen header.

<!-- 0.1.15 — Major: Decorator theming -->
#### 0.1.15
- **One decorator themes every window, tab, picker, message and tooltip.**
- Logo on start screen, neater menu buttons, smoother icons.

<!-- 0.1.14 — Major: Per-theme menu icons -->
#### 0.1.14
- **Menu icons for every theme**, or bring your own.
- Tidier, sectioned contact form.

<!-- 0.1.13 — Major: Country borders + time zones -->
#### 0.1.13
- **Country borders, names and time zones** when you zoom the globe.
- Log in local time or UTC, with your time zone in Settings.

<!-- 0.1.12 — Major: Aurora + transmit rings -->
#### 0.1.12
- **Redrawn aurora** at both poles.
- Optional transmit rings and data streams from your station.

<!-- 0.1.11 — Major: Search and filter -->
#### 0.1.11
- **Search and filter** the log by text, band, mode and period.

<!-- 0.1.10 — Major: Signal path colouring + display options -->
#### 0.1.10
- **Signal paths fade red → green** by strength, switchable.
- Show contacts by number, by age, or all — from Settings or the world view.

<!-- 0.1.9 — Major: Data tab + backup/export -->
#### 0.1.9
- **Data tab** with backup, ADIF and CSV export, and two kinds of reset.
- Choose how many recent contacts appear on the globe.
- Signal path ends show how each station was heard.

<!-- 0.1.8 — Major: Tabbed contact form + ADIF fields -->
#### 0.1.8
- **Contact form split into tabs**, with many more ADIF fields.
- Signal paths blend between the two strength reports.
- Headings and title bars follow your theme.

<!-- 0.1.7 — Major: Click-to-set RST meters -->
#### 0.1.7
- **Click-to-set signal meters** for RST.
- Globe nodes coloured by reports sent and received.

<!-- 0.1.6 — Fix: Compile error -->
#### 0.1.6
- Fixed a start-up compile error on the main menu.

<!-- 0.1.5 — Feature: Customisation -->
#### 0.1.5
- Your callsign on the main menu, plus a choice of **fonts and sizes**.

<!-- 0.1.4 — Feature: Globe zoom + labels -->
#### 0.1.4
- **Globe zoom**, contact labels, and a much fuller town list.

<!-- 0.1.3 — Feature: Grid squares + display options -->
#### 0.1.3
- **Town lists that fill in grid squares.**
- World view display options.

<!-- 0.1.2 — Feature: Country list + station identity -->
#### 0.1.2
- **Country list with flags**, and your own name, town and country.

<!-- 0.1.1 — Fix: Layout -->
#### 0.1.1
- Scrolling description, tabbed settings, menu bar in the browser.

<!-- 0.1.0 — Major: Foundation -->
#### 0.1.0
- **World view** with sun, moon, space weather and ham satellites.
- **Contact records**, ADIF import/export, storage and browser.
- Colour themes, editing and keyboard shortcuts.
- Main menu, settings and lookup lists.
- Tooltips, elevation shading and lower CPU use.

---

## Source Code

Source code is in the [`Source` folder](https://github.com/caffeinemonster/QSOLogger/tree/main/Source).

The application is fully open source (**MIT Licence**) — free to use, download, distribute, edit, remix, do with it what you want.

Future iterations: [github.com/caffeinemonster/QSOLogger](https://github.com/caffeinemonster/QSOLogger/)

## Build Environment

- Visual Studio 17.5

## Coding Notes

This was written with a range of AI tools, with me reviewing, editing, and testing the output throughout. I've been developing software since 1997, and working this way has been genuinely instructive: reading how the models structure code, and pushing them for efficiency and for code that's readable and editable by a human, not just a machine. It's released under the MIT licence and is fully open source. Features I'd long dreamed of but never implemented, held back by time and research constraints. Work that would have taken months or years of planning. It's an experiment. Let's see where it goes.

## Contact points

## QSOLogger Resources

- **GitHub Repository:** [QSOLogger on GitHub](https://github.com/caffeinemonster/QSOLogger)
- **Reddit Page:** [QSOLogger on Reddit](https://www.reddit.com/r/QSOLogger)
- **QRZ Page:** [M6TIX on QRZ.com](https://www.qrz.com/db/M6TIX)

## Credits

Towns: GeoNames (CC BY 4.0). Flags: flag-icons (MIT). Coastlines: Natural Earth. Elevation: NASA-derived map from three-globe. Space weather: NOAA SWPC. Orbits: CelesTrak. Satellite frequencies: SatNOGS DB (CC BY-SA 4.0). Satellite positions are approximate; aurora and meteors are decoration.   
