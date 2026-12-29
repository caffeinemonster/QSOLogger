![QSO browser / editor STABLE 0.2.17](docs/images/browser.png)

STABLE 0.2.17 - QSO Browser / Editor

![QSO browser / editor STABLE 0.2.17](docs/images/worldview.png)

STABLE 0.2.17 - World view

![QSO browser / editor STABLE 0.2.17](docs/images/worldviewzoom.png)

STABLE 0.2.17 - World view zoomed.

| Cyberpunk Neon | Field Camouflage | Technical Colours |
|:---:|:---:|:---:|
| [![Main Menu](docs/images/thememainmenucyberpunkneon.png)](docs/images/thememainmenucyberpunkneon.png) | [![Main Menu](docs/images/thememainmenufieldcamouflage.png)](docs/images/thememainmenufieldcamouflage.png) | [![Main Menu](docs/images/thememainmenutechnicalcolours.png)](docs/images/thememainmenutechnicalcolours.png) |
| [![Browser](docs/images/themebrowsercyberpunkneon.png)](docs/images/themebrowsercyberpunkneon.png) | [![Browser](docs/images/themebrowserfieldcamouflage.png)](docs/images/themebrowserfieldcamouflage.png) | [![Browser](docs/images/themebrowsertechnicalcolours.png)](docs/images/themebrowsertechnicalcolours.png) |
| [![World View Zoom](docs/images/themeworldviewzoomcyberpunkneon.png)](docs/images/themeworldviewzoomcyberpunkneon.png) | [![World View Zoom](docs/images/themeworldviewzoomfieldcamouflage.png)](docs/images/themeworldviewzoomfieldcamouflage.png) | [![World View Zoom](docs/images/themeworldviewzoomtechnicalcolours.png)](docs/images/themeworldviewzoomtechnicalcolours.png) |
| [![World View](docs/images/themeworldviewcyberpunkneon.png)](docs/images/themeworldviewcyberpunkneon.png) | [![World View](docs/images/themeworldviewfieldcamouflage.png)](docs/images/themeworldviewfieldcamouflage.png) | [![World View](docs/images/themeworldviewtechnicalcolours.png)](docs/images/themeworldviewtechnicalcolours.png) |


![QSOLogger displaying real qrz adif data](docs/images/qrz.png)

Real world qrz adif file display.

# QSOLogger

A QSO logging application and ADIF radio data display & analysis tool.

QSOLogger is a basic QSO logging application that lets you import and modify ADIF
data from other logs and logging applications. It combines a number of useful display
configurations for radio operators who want a graphical overview of their data, logs
and contacts.

The build ethos for this project has been:

- **Human readable, well commented code**
- **Efficiency**
- **Locally stored data**, so the app can be used without an internet connection

Plenty of features are planned for future releases, but it currently feels stable
enough for testing.

## Features Overview

- **QSOBrowser** — a place to edit contacts and log QSO calls
- **Contact editor** — allows editing of contact data
- **World view** — an interactive, statistical mapped display of your data and
  contacts plotted on a 3D globe

## Full System features

# QSO Logger — New Features (0.2.6 → 0.2.17)

> **0.2.6 → 0.2.17:** Full-screen world view, per-station lat/lon,
> five new themes, satellite range alerts, and per-theme colour schemes.

<!-- 0.2.17 — Major: Satellite range alerts -->
## 0.2.17
- **Satellite range alerts** — sound and pop-up when a satellite comes into range.

<!-- 0.2.14 — Major: High-contrast themes -->
## 0.2.14
- **High contrast dark and light themes.**

<!-- 0.2.13 — Major: Cyberpunk neon theme -->
## 0.2.13
- **Cyberpunk neon theme** with matching icons and world view colours.

<!-- 0.2.12 — Major: RST meter styles + Field theme -->
## 0.2.12
- **Per-RST-meter style selection.**
- **Field camouflage theme.**

<!-- 0.2.11 — Major: Technical colours rework -->
## 0.2.11
- **Technical colours reworked:** needle S-meter, radar bearing scale, equipment colours.
- **Optional toolbar in full screen.**

<!-- 0.2.10 — Major: Per-theme world view colours -->
## 0.2.10
- **Each theme has its own world view colours.**

<!-- 0.2.9 — Major: Technical colours theme -->
## 0.2.9
- **Technical colours theme** with dial icons and a scaled signal meter.

<!-- 0.2.8 — Major: Full-screen world view -->
## 0.2.8
- **Full-screen World view:** Alt + Enter to enter, Esc to leave.

<!-- 0.2.7 — Major: Latitude/longitude -->
## 0.2.7
- **Latitude and longitude** for your station and contacts, used ahead of grid squares.

<!-- 0.2.6 — Major: Installer build -->
## 0.2.6
- **MSI and setup.exe installer builds.**

## Installation

Latest stable version QsoLogger-0.2.17-x64.msi

The installer (`QsoLogger-0.2.17-x64.msi`) is inside the `Installer` folder.

1. Download the installer.
2. Run it to get started / upgrade your previous install.

Optionally download from here: 

[https://github.com/caffeinemonster/QSOLogger/blob/main/Installer/QsoLogger-0.2.17-x64.msi]

(Right click link and choose "Save link as ...")

## Test / unstable

For those of you wanting to try out the latest features between stable updates i've added an unstable/test upload where you can try every feature not too fussed about stable uploads and potential bugs with the code.

(LATEST) [https://github.com/caffeinemonster/QSOLogger/blob/main/Installer/QsoLogger-0.2.17-x64.msi]

Source code for old & current versions can be found here [https://github.com/caffeinemonster/QSOLogger/tree/main/Source]

Current and old installers can be found here [https://github.com/caffeinemonster/QSOLogger/tree/main/Installer]

## Source Code

Source code, as promised, is contained in the `Source` folder.

The application is totally open source (MIT Licence) — free to use, download,
distribute, edit, remix, do with it what you want.

Future iterations of this project will be found here:
<https://github.com/caffeinemonster/QSOLogger/>

## Coding Notes

Coded using Claude AI — that isn't to say I haven't had good oversight of the code
and final output. I've worked in software development since 1997, and I've been
reading, editing, adding to and amending the code. It's really been an enlightening
journey.

I used Claude only because I'd heard others talk about how good the model is for
creating code. Well, to say it's pretty good would be an understatement. It's
actually been a pleasure reading the code Claude generates and examining how the
model produces it when prompted for openness and efficiency.

Anyway, enough from me on this — it's an experiment, let's see where it goes. One
final note: it's done the work that would have literally taken me months or years of
planning, instead executed at blistering speed. Features I'd only dream of
implementing, taken in its stride.

## Build Environment

- Visual Studio 17.5
