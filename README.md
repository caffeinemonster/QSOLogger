![QSO browser / editor (v2.11 UNSTABLE)](docs/images/browser.png)

v2.11 Unstable - QSO Browser / Editor

![QSO browser / editor (v2.11 UNSTABLE)](docs/images/worldview.png)

v2.11 Unstable - World view

![QSO browser / editor (v2.11 UNSTABLE)](docs/images/worldviewzoom.png)

v2.11 Unstable - World view zoomed.

| Cyberpunk Neon | Field Camouflage | Technical Colours |
|:---:|:---:|:---:|
| [![Main Menu](docs/images/thememainmenucyberpunkneon.png)](docs/images/thememainmenucyberpunkneon.png) | [![Main Menu](docs/images/thememainmenufieldcamouflage.png)](docs/images/thememainmenufieldcamouflage.png) | [![Main Menu](docs/images/thememainmenutechnicalcolours.png)](docs/images/thememainmenutechnicalcolours.png) |
| [![Browser](docs/images/themebrowsercyberpunkneon.png)](docs/images/themebrowsercyberpunkneon.png) | [![Browser](docs/images/themebrowserfieldcamouflage.png)](docs/images/themebrowserfieldcamouflage.png) | [![Browser](docs/images/themebrowsertechnicalcolours.png)](docs/images/themebrowsertechnicalcolours.png) |
| [![World View Zoom](docs/images/themeworldviewzoomcyberpunkneon.png)](docs/images/themeworldviewzoomcyberpunkneon.png) | [![World View Zoom](docs/images/themeworldviewzoomfieldcamouflage.png)](docs/images/themeworldviewzoomfieldcamouflage.png) | [![World View Zoom](docs/images/themeworldviewzoomtechnicalcolours.png)](docs/images/themeworldviewzoomtechnicalcolours.png) |
| [![World View](docs/images/themeworldviewcyberpunkneon.png)](docs/images/themeworldviewcyberpunkneon.png) | [![World View](docs/images/themeworldviewfieldcamouflage.png)](docs/images/themeworldviewfieldcamouflage.png) | [![World View](docs/images/themeworldviewtechnicalcolours.png)](docs/images/themeworldviewtechnicalcolours.png) |


![QSOLogger displaying real qrz adif data. (v2.14 UNSTABLE)](docs/images/qrz.png)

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

# QsoLogger: what your log tells you

Features in version 0.2.6 that give feedback from your own contacts. Dedicated statistical reports are not built yet.

## Log browser

- **Log size:** the total number of contacts in your log.
- **Search and filter results:** how many contacts match, for example *Showing 12 of 300 QSOs*. Filter by search words, band, mode and time period (last hour to last 12 months).
- **Sorting:** order the log by columns such as callsign, time, band, frequency, mode or country.
- **Country flags:** shows the country worked beside each contact, where the name is recognised.
- **Import summary:** after an ADIF import, the number of contacts added, skipped as duplicates and unreadable.

## Signal reports

- **RST meter:** readability and signal strength (plus tone on CW), coloured red, amber or green as you log.
- **Contact dots:** each dot on the globe shows the report you sent (left half) and received (right half). Red is readability 1–2 or strength 1–3, amber is readability 3 or strength 4–6, green is better than both, and grey means no RST report.
- **Signal paths:** lines from your station fade from the sent strength to the received strength, from red (S1) through amber (S5) to green (S9).

## World view

- **Where you have been heard:** plots contacts that have a grid square.
- **Contact selection:** show the latest 10 to 200 contacts, those from a recent period (last hour to 12 months), or all of them.
- **Distance:** kilometres from your grid square to each contact, shown as a label or on the contact card.
- **Furthest contact:** the callsign and distance of the furthest contact currently shown (**Rings** on).
- **Radar sweep:** range rings scaled to your furthest shown contact, with each contact pinged at its bearing from you.
- **Contact card:** date and time (UTC), band, frequency, mode, both signal reports, name, location, grid square, distance and comment.
- **Country card:** your number of contacts with grid squares in that country, the bands used and the date of the latest one. Zoom in and hover over the country name.
- **Bands and power:** data stream colour shows the band, with a legend. Pulse size shows your transmit power outbound and theirs inbound, when recorded. Up to 40 shown contacts are animated.

## Getting your data out

- **ADIF import / export:** the whole log, for other logging programs.
- **CSV import / export:** the whole log, for your own analysis in a spreadsheet.

## Notes

- Distances and map positions come from grid squares, so they are approximate. ADIF latitude and longitude are not used.
- Distances, paths, rings and radar need your own grid square in **Settings**.
- Animations are decorative. They do not show live transmissions, propagation or reception.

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
