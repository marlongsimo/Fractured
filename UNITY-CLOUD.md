# Fractured 0.10.0 aus Unity Cloud laden

Dieser Weg läuft vollständig im Browser. Das MacBook braucht weder Unity Hub noch Xcode. Verwendet wird das Unity-Projekt mit Neo Harbor, VEX, Lyra, Pulse, Spark, Rift und Vesper72. Der Build ist für Apple Silicon bestimmt.

## Einmalig verbinden

1. Im [Unity Dashboard](https://cloud.unity.com/) mit einer Unity ID anmelden oder eine ID erstellen. Organisation auswählen und das Cloud-Projekt Fractured anlegen.
2. Unter Development → Build Automation → Configurations den Dienst einrichten. Vor der Aktivierung die angezeigten Preise für Mac-Bauzeit und Speicherung prüfen. Wenn eine Zahlungsfreigabe verlangt wird, erst über das gewünschte Budget entscheiden.
3. Als Quelle GitHub verbinden und Zugriff auf [marlongsimo/Fractured](https://github.com/marlongsimo/Fractured) beschränken. Für ein öffentliches Repository kann auch die Git-URL ohne Schreibrechte genügen.
4. Über Target setup eine Konfiguration für macOS erstellen. Automatische Starts für den ersten Test deaktivieren. So löst ein neuer Commit keine zusätzlichen Build-Minuten aus.

| Einstellung | Wert |
|---|---|
| Name | Fractured-Mac |
| Repository | https://github.com/marlongsimo/Fractured.git |
| Branch | main |
| Projekt | Stammordner, Unterordner leer lassen |
| Builder | macOS, bevorzugt Apple Silicon |
| Unity | 6000.0.85f2 laut ProjectSettings/ProjectVersion.txt |
| Plattform | macOS Standalone Player, Apple Silicon ARM64 |
| Scripting Backend | Mono |
| Development Build | Aus |
| Bundle ID | com.marlongsimo.fractured |
| Scene List | Projektvorgabe beibehalten |
| Advanced settings → Pre-export method | `MacBuild.ConfigureCloud` |
| Advanced settings → Post-build script | `Mac/cloud.sh` |

Die Cloud ruft den Export selbst auf. Das Feld Post-export method bleibt leer. Die Startszene ist absichtlich leer. Range2080 erzeugt beim Laden die Karte, das Menü und die Spielobjekte.

## Download

Speichern und einmal **Build** wählen. In Build History nach erfolgreichem Lauf die Artefakte öffnen. Bei einem Player-ZIP liegt darin die Datei `Fractured-0.10.0-arm64.dmg` mit SHA-256-Prüfsumme. Wenn der Builder die App als Verzeichnis bereitstellt, schreibt das Skript die DMG separat ins Ausgabeverzeichnis. Ob Unity sie dort als eigenes Artefakt anzeigt, muss der erste Lauf bestätigen. Bei fehlender DMG die Ausgabe von Mac/cloud.sh prüfen. DMG öffnen und Fractured in Programme ziehen.

## Signatur für die Weitergabe

Für einen Test ist kein Apple-Zugang im Skript erforderlich. macOS kann ein noch nicht notarisiertes Spiel blockieren. Für den regulären Download im Unity-Dashboard unter Signing Credentials die [macOS-Signierung und Notarisierung](https://docs.unity.com/en-us/build-automation/sign-build-artifacts/sign-a-macos-application) aktivieren. Developer ID Application inklusive privatem Schlüssel als passwortgeschützte .p12, Team-ID, Apple-Account und app-spezifisches Passwort ausschließlich dort hinterlegen. Bei Bedarf Mac/Mono.plist als Entitlements-Datei verwenden. Das Apple-Entwicklerkonto allein ersetzt das Zertifikat nicht.

Für eine strikte Freigabe `FRACTURED_NOTARIZED=1` als Umgebungsvariable des Build-Ziels setzen. In diesem Modus muss die App vor dem Verpacken eine gültige Signatur und ein angeheftetes Ticket haben. Das Skript prüft Gatekeeper und verändert die App nicht. Die DMG ist der Transportbehälter und wird hier nicht separat notarisiert.

## Prüfung und Fehler

Im Protokoll nach `MacBuild.ConfigureCloud` und `DMG fertig` suchen. Bei Problemen nur die erste Fehlermeldung ohne Zugangsdaten oder temporäre Download-Links teilen. Mit `bash Source/check-cloud.sh` lässt sich der Ablauf mit simulierten Werkzeugen prüfen. Der Cloud-Bau und der erste Spieltest auf einem Mac bleiben eigene Prüfungen.

[Dokumentation der Unity-Build-Schritte](https://docs.unity.com/en-us/build-automation/advanced-build-configuration/run-custom-scripts-during-the-build-process)
