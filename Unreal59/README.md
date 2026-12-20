# Fractured 0.13.0 · Unreal Engine 5.9

Dieser Entwicklungsstand enthält das lokale Spiel für einen Menschen und fünf KI-Helden. Die Unreal-Kompilierung, der Import im Editor, der erste Spieltest und das Verpacken auf macOS stehen noch aus. Tide/Preview enthält Paketvorschauen sowie die neuen VEX-Aufnahmen. Tide ist der interne Projektname.
[VEX · neues Modell und Blender-Szene](Tide/Tools/VexArt/README.md) · [Studioaufnahme](Tide/Preview/Vex_Studio.png) · [Gegnerfarbe](Tide/Preview/Vex_Orange.png)


## Auf dem Mac starten

1. ZIP in einen neuen, beschreibbaren Ordner entpacken. Unreal Engine 5.9 aus dem Epic Games Launcher, vollständiges Xcode mit Metal und Python 3.9 oder neuer werden benötigt. Xcode einmal öffnen und die Komponenten installieren. Die Startprüfung erwartet Apple Silicon und Xcode ab 26.0, ausgenommen 26.4. Empfohlen ist 26.1.1.
2. Terminal öffnen, `bash ` mit Leerzeichen tippen, **Start.command** hineinziehen und Enter drücken. Bei abweichendem Installationsort den Ordner UE_5.9 angeben. Der Standard ist `/Users/Shared/Epic Games/UE_5.9`.
3. Das Fenster offen lassen. Beim ersten Start werden das Spielmodul kompiliert, die gelieferten Dateien importiert und die Karte erstellt. Unreal startet im Spielfenster. Für weitere Starts wird der abgeschlossene Import wiederverwendet. Für einen neuen Import bei geschlossenem Editor die Datei Tide/Saved/TideReady.txt entfernen.
4. Zum Erstellen einer lokalen Test-DMG denselben Ablauf mit **DMG.command** wiederholen. Die Ausgabe liegt in Builds/Fractured-UE-0.13.0-arm64.dmg. Die lokale Signatur ist für den eigenen Mac gedacht. Für eine öffentliche, notarisierte Ausgabe benötigt der separate Schalter `--release` ein Developer-ID-Zertifikat und ein eingerichtetes Notary-Profil.

Der Starter wählt automatisch ein natives ARM64-Python, auch wenn Terminal über Rosetta läuft. Bei einer älteren Ausgabe genügt es, Start.command im entpackten Ordner zu ersetzen.

Bei Problemen die letzten Fehlermeldungen aus **Builds/Build.log** und gegebenenfalls Tide/Saved/Logs/Tide.log prüfen. Falls Metal fehlt, in Xcode unter Settings → Components die Metal Toolchain installieren. Die Engine selbst ist im Download nicht enthalten. Unity und Blender werden zum Spielen nicht benötigt.

## Erste Runde

Im Menü einen Helden wählen und Core Break starten. Das eigene Team trägt Türkis, Gegner Orange. Nach 15 Sekunden Kaufzeit bleiben 90 Sekunden zum Angriff auf A oder B. Zum Platzieren 2 Sekunden ruhig E halten. Danach hat die Verteidigung 30 Sekunden, die Entschärfung dauert 4 Sekunden. Bewegung und Loslassen brechen ab. Nach sechs Runden wechseln die Seiten. Sieben Siege gewinnen das Match.

| Aktion | Eingabe |
|---|---|
| Bewegen, sprinten, ducken, springen | WASD, Umschalt, Strg oder C, Leertaste |
| Zielen und feuern | Rechte und linke Maustaste |
| Shop, Core, Nachladen | B, E halten, R |
| Spark, Rift, Vesper72, SURGE-5, ORION-12 | 1, 2, 3, 7, 8 nach Freischaltung |
| Vesper-Feuermodus, Heldenfähigkeiten | V, Q und F |
| Pause, Heldenansicht | Esc, J |
| In der Heldenansicht | H wechselt Figur, G Teamfarbe, Pfeiltasten Clip, A/D drehen |

Training bietet drei Relay-Drohnen. In der Erkundung lässt sich die Karte in Ruhe prüfen. Gamepad-Eingaben sind vorbereitet. Online-Matches und ein Xbox-Build gehören noch nicht zu diesem Stand.

## Umfang und Prüfungen

Neo Harbor verwendet 933 Platzierungen. Die gelieferten 5v5-Startpositionen sind für 3v3 ausgewählt. VEX, Lyra und Pulse verwenden Körper und eigene Ego-Arme. Für die zwei neuen Waffen sind die Spezialaktionen teils mit Vesper-Posen belegt. SURGE-5 lädt einzelne Patronen nach, ORION-12 hat ein Zielfernrohr und zwölf Schuss. Beide haben vorerst unbegrenzte Reserve. Streuung, Schaden, Trefferverlangsamung und Schildwirkung sind für den Spieltest abgestimmt und noch zu bewerten.

Für die portablen Tests im Ordner Tide mit C++20, Node, Python, NumPy, SciPy, tree-sitter und tree-sitter-cpp `bash QA/check.sh` ausführen. Die Prüfungen umfassen Regeln, Wege, Dateien, Syntax und simulierte Mac-Abläufe. Der unabhängige FBX-Test läuft mit `blender -b --factory-startup --disable-autoexec --python-exit-code 1 -P QA/BlenderAudit.py`. Die ursprünglichen Anleitungen unter Lieferstand dokumentieren die gelieferten Pakete.
