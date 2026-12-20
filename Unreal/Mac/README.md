# Fractured UE 0.1.0 auf Apple Silicon

Diese Anleitung baut den separaten Unreal-Prototyp als **Development-App für ARM64**. Das Unity-Projekt und dessen Installationspakete bleiben unverändert. Kompilieren und Verpacken laufen lokal auf deinem MacBook oder auf einem dedizierten Mac. Auf dem MacBook, auf dem du nur spielen möchtest, genügt anschließend die fertige DMG.

## Schnellstart mit dem vorbereiteten ZIP

1. ZIP entpacken. Unreal Engine 5.5 und Xcode wie unten in Schritt 1 bis 3 einrichten. Im Terminal mit `python3 --version` Python ab 3.9 überprüfen. Das ZIP enthält alle vorbereiteten Modelle, Posen und Audiodaten. Blender, Unity, GitHub-Runner und Apple-Developer-Zugang entfallen für diesen lokalen Test.
2. Im Terminal `bash` und ein Leerzeichen tippen. Die Datei `Unreal/Mac/Start.command` aus dem Finder in das Fenster ziehen und Enter drücken. Bei abweichendem Installationsort fragt das Skript nach dem Ordner UE_5.5.
3. Das Fenster während des Builds geöffnet lassen. Bei Erfolg zeigt der Finder die DMG. Bei einem Fehler stehen Details in `Builds/UnrealMac/Build.log`. Vor einer Weitergabe des Fehlerauszugs persönliche Pfade und Zugangsdaten prüfen.

## Auf dem Build-Mac einrichten

1. Einen Apple-Silicon-Mac mit macOS ab 13.5, ausreichend freiem Speicher für Unreal Engine, Shader-Cache, Archiv und temporäre Kopien sowie einer angemeldeten grafischen Sitzung verwenden. Der Prozess muss nativ als `arm64` laufen.
2. Unreal Engine 5.5 mit Mac-Plattformunterstützung über den Epic Games Launcher installieren. Den Editor einmal starten. Die Engine-Verzeichnisse müssen zum angemeldeten Benutzer passen. Diese Anleitung geht von einer installierten Engine mit vorhandenem UnrealEditor und UnrealPak aus.
3. Vollständiges Xcode passend zu UE 5.5 installieren. Epic nennt 15.2 als Untergrenze und 15.4 als Empfehlung. Xcode öffnen, Lizenz bestätigen und die zusätzlichen Komponenten installieren. In Xcode unter Settings → Locations die passende Version der Command Line Tools auswählen. Bei mehreren Versionen lässt sich `DEVELOPER_DIR` für den Prozess setzen.
4. Nur für den Neubau aus dem Repository zusätzlich Blender 4.3.2 und Python 3 ab 3.9 installieren. Das vollständige Fractured-Repository auschecken, einschließlich der Originalmodelle und Texturen. Alle folgenden Befehle im Stammordner ausführen.
5. Die Pfade an die tatsächliche Installation anpassen. `UE_ROOT` zeigt auf den Ordner **über** Engine.

```bash
export UE_ROOT="/Users/Shared/Epic Games/UE_5.5"
export BLENDER_BIN="/Applications/Blender.app/Contents/MacOS/Blender"
uname -m
python3 --version
"$BLENDER_BIN" --version
xcodebuild -version
xcrun --sdk macosx --find metal
test -f "$UE_ROOT/Engine/Build/BatchFiles/RunUAT.sh"
bash Unreal/Mac/build.sh
```

Der erste Lauf kann lange dauern, weil der Mac die Editor-Module und Shader kompiliert. Das Skript ruft selbst `bash Unreal/Tools/prepare.sh` auf, prüft die FHM-Dateien, baut `FracturedUEEditor` und erzeugt das Material `M_Harbor` über die Python-Schnittstelle des Editors. Danach verwendet es RunUAT mit BuildCookRun für die Karte `/Engine/Maps/Entry` und überprüft das Pak-Inhaltsverzeichnis. Es erwartet alle erzeugten Baked-Dateien im App-Bundle. Bei abweichendem Archivlayout bricht es ab, damit keine unvollständige App verteilt wird.

## Starttest und Ergebnis

Das Skript signiert die kopierte App standardmäßig lokal mit einer Ad-hoc-Signatur. Dann startet es das Spiel mit Grafik in einem Fenster und wartet höchstens 150 Sekunden auf den Abschluss. Es prüft den Exitcode und den Marker `FRACTURED_UE_SMOKE_OK` in `Builds/UnrealMac/Smoke.log`. Ein bestandener Starttest bestätigt keine vollständige Spielrunde oder Zielbildrate.

Eine Sitzung ohne Fensterzugriff kann `bash Unreal/Mac/build.sh --skip-smoke` zum reinen Pakettest verwenden. Manche Editor- oder Metal-Schritte können dennoch eine grafische Sitzung erfordern. Ohne Starttest bleibt die tatsächliche Ausführbarkeit offen.

Nach erfolgreichem Lauf liegen beide Dateien in `Builds/UnrealMac/` bereit.

- `Fractured-UE-0.1.0-arm64.dmg`
- `Fractured-UE-0.1.0-arm64.dmg.sha256`

Nur Artefakte des letzten **erfolgreichen** Laufs verwenden. Bei einem Fehler bleiben ältere Pakete erhalten. Die Prüfsumme lässt sich im Download-Ordner mit folgendem Befehl prüfen.

```bash
shasum -a 256 -c Fractured-UE-0.1.0-arm64.dmg.sha256
```

Die DMG öffnen und FracturedUE.app in Programme ziehen. Eine Ad-hoc-Signatur ist für lokale Tests vorgesehen. Für die Weitergabe an einen anderen Mac die Apple-Variante verwenden. Diese vermeidet die typischen Gatekeeper-Einschränkungen lokaler Testpakete.

## Optional mit Developer ID und Apple-Notarisierung

Vorausgesetzt sind ein Apple-Developer-Konto, ein gültiges Zertifikat vom Typ **Developer ID Application** einschließlich privatem Schlüssel und ein bereits eingerichtetes `notarytool`-Profil im macOS-Schlüsselbund des Build-Benutzers. Zugangsdaten ausschließlich lokal im Schlüsselbund hinterlegen. Bei Bedarf das Profil interaktiv per `xcrun notarytool store-credentials` einrichten. Die beiden Umgebungsvariablen enthalten nur die Namen der lokalen Einträge.

```bash
security find-identity -v -p codesigning
export DEVELOPER_ID_APPLICATION="Developer ID Application: NAME (TEAM-ID)"
export NOTARY_PROFILE="PROFILNAME"
bash Unreal/Mac/build.sh --release
```

Nur diese Option übermittelt die App als ZIP und anschließend die DMG an Apple. Der Starttest bleibt Pflicht. Bei beiden Einreichungen sind der Status Accepted, ein angeheftetes Ticket und die Prüfung durch Gatekeeper erforderlich. Die Konfiguration bleibt Development. Es erfolgt keine Veröffentlichung auf einer Downloadplattform.

## Manueller GitHub-Lauf

- Eine **private**, vertrauenswürdige Kopie auf dem Branch `main` verwenden. Einen eigenen selbst gehosteten macOS-Runner ausschließlich dieser privaten Kopie zuweisen. Die Standardlabels `self-hosted`, `macOS`, `ARM64` und das zusätzliche Label `fractured-ue55` verwenden. Keinen Runner für öffentliche oder fremde Pull Requests freigeben.
- Unter Settings → Environments das Environment `unreal-mac` anlegen und auf `main` beschränken. Branchschutz sowie eine Freigabe vor Builds mit Apple-Zugang einrichten, soweit im GitHub-Tarif verfügbar. Der Build-Benutzer benötigt Zugriff auf die grafische Sitzung und bei der Apple-Variante auf seinen Schlüsselbund.
- Als Environment-Variablen `UE_ROOT` und `BLENDER_BIN` setzen. Optional `DEVELOPER_ID_APPLICATION` und `NOTARY_PROFILE` ergänzen. Keine privaten Schlüssel, Passwörter oder API-Dateien einchecken.
- Unter Actions → **Fractured UE · Mac ARM64** → Run workflow den Branch `main` wählen. Für einen Standardlauf beide Schalter ausgeschaltet lassen. Der Workflow läuft ausschließlich auf manuellen Aufruf. Bei öffentlichem Repository oder anderem Branch wird der Job übersprungen.
- Nach Erfolg das Artefakt `Fractured-UE-0.1.0-arm64` herunterladen. Es enthält DMG und Prüfsumme, wird sieben Tage aufbewahrt und ist nur nach den Zugriffsregeln der privaten Kopie verfügbar.

## Prüfung ohne Mac

```bash
bash -n Unreal/Mac/build.sh
python3 -B Unreal/Mac/test_build.py
actionlint .github/workflows/unreal-mac.yml
```

Die Simulation ersetzt Apple- und Epic-Befehle durch lokale Testfunktionen. Sie prüft Ablauf, Pfade mit Leerzeichen, fehlende Inhalte, Architektur, Smoke-Marker, Prüfsummen und Fehler bei der Notarisierung. Sie erzeugt keine spielbare App. Ein echter Mac-Lauf ist für Aussagen über Xcode, Unreal, Metal, Signatur und Startverhalten erforderlich.

## Kostenloser GitHub-Mac für den öffentlichen Hauptzweig

[Erster Probelauf](https://github.com/marlongsimo/Fractured/actions/runs/50628998672) auf `macos-15` mit Apple Silicon, drei virtuellen CPU-Kernen, 7 GiB RAM, 43 GiB freiem Speicher und Xcode 16.4. Der freie Platz kann je Lauf schwanken. Metal-Gerät und Shader-Compiler waren verfügbar. Die C++-Regeln, die Inhaltsprüfung und sechs simulierte Pipeline-Tests bestanden. Auch das Anlegen und Verifizieren eines kleinen Testabbilds gelang. Dieses Abbild enthält nur eine Textdatei und wird gelöscht.

Der Versuch endete vor dem Kompilieren des Unreal-Projekts. Der Runner hatte keine installierte Engine am erwarteten Pfad und kein vollständiges Paar von Archiv-Zugangsdaten. Speicherbedarf, Laufzeit, Spielstart und Mac-Kompatibilität von UE 5.5 mit diesem Xcode sind offen.

Der Workflow [Fractured UE · GitHub Mac](https://github.com/marlongsimo/Fractured/actions/workflows/unreal-github-mac.yml) startet manuell auf `main` oder nach Änderungen an seinem YAML und Prüfshellskript. Er verwendet nur den öffentlichen Standard-Runner. Das separate Verfahren für einen privaten eigenen Mac bleibt erhalten.

Für einen erneuten Versuch mit Engine kann der Repository-Inhaber ein von ihm rechtmäßig für diesen isolierten Build nutzbares privates Mac-ZIP von UE 5.5 bereitstellen. Es muss `Engine/Build/Build.version`, die ausführbaren Mac-Werkzeuge und alle benötigten Engine-Inhalte direkt unter `Engine/` enthalten. Das Fractured-Quellpaket und die ZIP-Datei des Epic-Quellcodes erfüllen diese Voraussetzung nicht.

- In den Actions-Secrets des Repositorys `UE55_MAC_ZIP_URL` für einen kurzlebigen HTTPS-Leselink und `UE55_MAC_ZIP_SHA256` für die unabhängig ermittelte SHA-256-Prüfsumme eintragen. Das Archiv und der Link bleiben privat. Die Engine gehört weder ins öffentliche Repository noch in ein Artefakt.
- Vor der Freigabe den aktuellen Stand von `main` und die Zugriffsrechte der Mitwirkenden prüfen. Der Download und die entpackte Engine müssen vorübergehend gleichzeitig auf den Runner passen. Ein weiterer Engpass kann der Platz für Shader und die Build-Ausgabe sein.
- Nach erfolgreichem Build und Starttest enthält das GitHub-Artefakt für einen Tag die lokal signierte DMG und Prüfsumme. Eine Freigabe als Release, Apple-Notarisierung und automatischer Download in der Projektzentrale stehen noch aus.
