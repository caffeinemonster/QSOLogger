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

That's it — your log is stored at `Documents\QsoLogger\log.db` (a single SQLite file you can back up or open with other tools).

### Test / unstable builds

Want to try features between stable releases? Grab the latest test build:

[QsoLogger-0.2.25-x64.msi (Test build)](Installer/Test/QsoLogger-0.2.25-x64.msi)

To install the test version, click the above link, download the file using the download icon in the toolbar (Download raw file) save the file somewhere and run the .msi file to install or upgrade.

Main differences between 0.2.17 and 0.2.25:

No changes to the logging engine or data model — every recent change is
presentational, affecting how records are rendered rather than how they're
stored. The significant addition is **automatic viewport scaling to 20× on local
VHF and UHF contacts**. The world view previously held a fixed planetary scale,
so contacts within a few hundred kilometres collapsed into a single point at your
own QTH. The view now computes an appropriate zoom level per contact, which
resolves individual stations during VHF contests and satellite passes where many
are worked inside a short geographic radius. Alongside this, an **Add contact
action is now exposed in both the browser and the world view**, eliminating the
context switch back to the main menu during a QSO.

The world view toolbar has been rebuilt around **icon buttons in place of text
labels**, reclaiming horizontal space for the globe while preserving
discoverability through hover states. Screenshot handling now offers three
output targets: the QsoLogger directory, a user-selected file path, or the system
clipboard, with a dedicated capture control in the world view and the station
logo positioned alongside your callsign. Satellite alerts have had their heading
structure standardised, and an optional **randomised theme on startup** is
available. The remaining work is consistency: a dedicated About screen exposing
logo and version, the version number surfaced on every window, and window icons
aligned to their main menu button counterparts — the last of which makes version
context immediately available when reporting an issue.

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

Coded with a range of AI tools — that isn't to say I haven't had good oversight
of the code and final output. I've worked in software development since 1997,
and I've been reading, editing, adding to and amending the code. It's really
been an enlightening journey.

I chose these tools because I'd heard others talk about how good they are for
creating code. Well, to say it's pretty good would be an understatement. It's
actually been a pleasure reading the generated code and examining how the
models produce it when prompted for openness and efficiency.

Anyway, enough from me on this — it's an experiment, let's see where it goes.
One final note: it's done the work that would have literally taken me months or
years of planning, instead executed at blistering speed. Features I'd only
dream of implementing, taken in its stride.

## Credits

Towns: GeoNames (CC BY 4.0). Flags: flag-icons (MIT). Coastlines: Natural Earth. Elevation: NASA-derived map from three-globe. Space weather: NOAA SWPC. Orbits: CelesTrak. Satellite frequencies: SatNOGS DB (CC BY-SA 4.0). Satellite positions are approximate; aurora and meteors are decoration.   
