# FRACTURED · Body Motion 01

39 Ganzkörperaktionen für Vex 1.0, Lyra und Pulse. Die drei FBX-Dateien enthalten je ein Skelett mit 13 separaten Takes bei 30 fps. Die Spielfiguren stammen aus den vorhandenen Rig-Paketen. Sie sind im Unity-Animationspaket nicht doppelt enthalten.

## Unity 6

Der Mac-Build ruft über `MacBuild.ConfigureCloud` automatisch `FracturedMotionSetup.Build` auf. Im lokalen Editor vor dem ersten Play einmal **Tools → Fractured → Build Body Motion** wählen. Das Projekt verwendet die Körper unter `Assets/Resources/Vex`, `Assets/Resources/LyraRig/Models` und `Assets/Resources/PulseRig/Models`. Das Skript übernimmt die Humanoid-Avatare und erzeugt oder aktualisiert die drei Controller unter `Assets/Resources/BodyMotion`.

In einem Spiel mit V die Heldenansicht öffnen. Mit Links/Rechts durch 24 Clips bei VEX bzw. 29 bei Lyra und Pulse wechseln, mit Leertaste neu starten und mit A/D drehen. V schließt die Vorschau. Die Vorschau demonstriert die Körperbewegungen ohne Waffen- oder Kernmontage. In Core Break spielen die KI-Helden mit den kombinierten Controllern. Relay bleibt im Training. Die Bewegungen der Ego-Arme bleiben separat.

Für einen Einzeltest kann im Play Mode unter **Tools → Fractured → Body Motion Preview** ein aktiver Ganzkörper-Animator mit Controller ausgewählt werden. Falls Unity keinen gültigen Humanoid-Avatar erkennt, Rig-Zuordnung und T-Pose am Körpermodell prüfen.

Bei manuellem Import unter Rig für die Motion-FBX **Humanoid → Copy From Other Avatar** wählen und das Avatar des zugehörigen Körpers einsetzen. Die Takes können ein Präfix wie `Armature|` tragen. Für die Zustandsnamen zählt der letzte Teil. Root Transform Rotation, Position Y sowie XZ jeweils in die Pose backen. Nur die drei Endlosschleifen wiederholen.

## Aktionen

| Name | Frames | Dauer | Verwendung |
|---|---|---|---|
| Idle | 0–90 | 3,00 s | Atembewegung, Schleife |
| Walk | 0–32 | 1,07 s | Gehen vorwärts, Schleife |
| Sprint | 0–22 | 0,73 s | Sprint vorwärts, Schleife |
| Crouch | 0–24 | 0,80 s | Absenken und halten |
| Jump | 0–18 | 0,60 s | Ausholen und Beine anziehen |
| Land | 0–18 | 0,60 s | Abfedern und Aufrichten |
| Aim | 0–12 | 0,40 s | Aus der Bereitschaft ins Visier |
| Fire | 0–9 | 0,30 s | Rückstoß aus der Zielhaltung |
| Reload | 0–54 | 1,80 s | Linke Hand löst und wechselt das Magazin |
| Hit | 0–18 | 0,60 s | Trefferreaktion mit Rückkehr |
| Death | 0–45 | 1,50 s | Sturz nach hinten, Endpose halten |
| Plant | 0–60 | 2,00 s | Kern platzieren |
| Defuse | 0–120 | 4,00 s | Kern entschärfen |

Die Controller starten in Idle. Alle weiteren Zustände werden explizit angesteuert. Es gibt keine automatischen Übergänge oder Änderungen an der Spiellogik. Beispiel für den Controller eines Helden

```csharp
animator.CrossFadeInFixedTime("Base Layer.Reload", 0.08f, 0, 0f);
```

Nach einmaligen Aktionen wieder in den gewünschten Zustand überblenden. Bei Jump die letzte Pose bis zum Bodenkontakt halten und dann Land starten. Bei Crouch und Aim die Endpose halten. Fire beginnt und endet in der Zielhaltung. Das Gameplay bestimmt den Abschluss von Plant und Defuse sowie mögliche Abbrüche.

## Montage und Grenzen

Die Bewegungen sind für die Proportionen der jeweiligen Figur berechnet. Pulse behält seinen zusätzlichen Antennenknochen. Die Rift diente als Griffreferenz. Waffe, Magazin und Energiekern sind externe Objekte. Beim Nachladen etwa ab Frame 10 lösen und um Frame 42 wieder einsetzen. Die tatsächliche Montage, Greifkorrekturen per IK, Waffenereignisse, Kollisionen und die Spiellogik bleiben im Projekt. Die Ego-Arme haben separate Animationen und werden hier nicht verändert.

## Prüfung

Mit `blender -b --factory-startup --python-exit-code 1 -P Source/BodyMotion/check.py` aus dem Projektordner alle FBX-Takes mit dieser Tabelle und den vorhandenen Körpermodellen vergleichen. Der Test umfasst Framerate, Framegrenzen, Namen und Knochenhierarchien. Unity-Import, Humanoid-Retargeting, Kontakte und Übergänge müssen im Editor oder im Mac-Build geprüft werden.
