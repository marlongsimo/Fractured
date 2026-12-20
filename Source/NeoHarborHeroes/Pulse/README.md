# Pulse · Neo Harbor · Unity 6 Built-in

1. Den Ordner Assets aus diesem Paket ins Projekt kopieren. Das bisherige Modell unter `Assets/Resources/PulseRig/Models/Pulse.fbx` benötigt ein gültiges Humanoid-Avatar. Bei Bedarf über Rig → Configure die Zuordnung prüfen. Die neue FBX enthält nur das animierte Skelett. Die Blender-Datei enthält das vollständige Modell mit Ausstattung.
2. **Tools → Fractured → Harbor → Build Pulse** importiert 16 Takes und erstellt einen separaten Animator Controller mit drei Ebenen. Diesen auf einer Kopie der Außenfigur testen. Apply Root Motion deaktivieren. Die bestehenden Controller, Ego-Arme und das Gameplay bleiben unverändert.
3. Die Basisebene startet in Idle. Zustände mit den Namen aus Pulse_Clips.csv ansteuern. Für Richtungswechsel phasengleich überblenden. Als Ausgangswert 0,12 bis 0,2 Sekunden wählen. Besonders den Wechsel vom seitlichen Schritt in den Sprint weich überblenden. Die Spiellogik übernimmt die Weltbewegung und Sprunghöhe.
4. **AdditiveArms** verwendet die drei Grip-Aktionen. Frame 0 ist die gemeinsame neutrale Griffreferenz. Frames 1–2 halten die jeweilige beidhändige Zielpose. Der Importer trennt die Referenz ab und setzt die Geschwindigkeit der statischen Zustände auf null. Die Ebene startet mit Gewicht 0. Zum Zielen etwa `animator.Play("AdditiveArms.Grip_Rift", 1, 0f)` aufrufen und Gewicht 1 der Ebene einblenden.
5. **UpperBody** überschreibt nur linken Arm und Finger für die freie Hand. Zum Auslösen die gewünschte Aktion auf Ebene 2 bei Zeit 0 starten und das Gewicht einblenden. Am Ende wieder ausblenden. Die übrigen Körperteile laufen auf den darunterliegenden Ebenen weiter. Die Übergänge sind bewusst nicht mit der Eingabesteuerung verdrahtet.

## Timing und Ereignisse

Die CSV enthält alle Clipnamen, Framebereiche, Ebenen und Auslöser. Mehrere Zeilen pro Clip bedeuten mehrere Ereignisse. 30 fps ab Frame 0. JumpStart endet in der FBX bei Frame 7 und im Unity-Importer bei 6,9 für 0,23 s. Probe_Fire endet in der FBX bei Frame 17 und in Unity bei 16,5 für 0,55 s. Das Skript verwendet LastUnity für den Schnitt. In Blender sind die Marker in den Aktionen auf ganze Frames gerundet. Für Ereignisse mit halben Frames ist die CSV maßgeblich. Events in der Spielsteuerung über die CSV auslösen oder mit passenden Empfängermethoden einrichten. Das Paket registriert keine automatischen Funktionsaufrufe.

52 Humanoid-Knochen und AntennaHinge bleiben erhalten. Scanner, ScannerScreen und ScanOrigin folgen dem linken Unterarm. Die Antenne federt leicht nach. Sensor_Place verwendet den ganzen Körper. An Frame 20 liegt die Mittelfingerspitze etwa 6 mm über dem Boden vor dem linken Fuß. Sensor an der Bodenfläche unter dem Kontaktpunkt aufsetzen. Probe_Fire nutzt Frame 9 als Auslöser am ScanOrigin. Bei den drei geprüften Zielposen wurden keine Überschneidungen der Waffen mit Visier oder Antenne festgestellt. Den zusätzlichen Antennenkanal nach dem Humanoid-Import im Projekt prüfen.

## Kontrolle

Die Quelldatei in Blender 4.3 öffnen und im Action Editor die Aktion auswählen. Bei den Griffen für die Zielhaltung auf Frame 1 wechseln. Die Bilder zeigen die Außenfigur auf neutralem Grund. Nur für die Griffkontrolle ist eine separate Rift eingeblendet. Waffen, Geräte und Leuchteffekte werden nicht mit exportiert. Anker befinden sich im Körpermodell. Einheiten Meter, Bodenursprung zwischen den Füßen, in Unity Y oben und +Z vorwärts.

FBX in Blender erneut eingelesen. Geprüft wurden Bindepose, Hierarchie, Clipbereiche, stationäre Armatur und geschlossene Zyklen. Die Ergebnisse nach Humanoid-Retargeting, Controller und exakte Waffenmontage sind noch in Unity zu prüfen.
