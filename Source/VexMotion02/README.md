# VEX · Body Motion 02

Ergänzung für Vex 1.0, 1,85 m, 52 Knochen, 30 fps. Die neue FBX enthält elf Takes auf dem Skelett. Das texturierte Körpermodell steckt in der Blender-Datei. Die 13 Aktionen aus Body Motion 01 und die Ego-Arme bleiben in ihren bisherigen Paketen.

## Unity 6 · Built-in

1. Im vorhandenen Fractured-Projekt den Ordner Assets aus dem ZIP ergänzen. Das Originalmodell unter `Assets/Resources/Vex/Vex.fbx` benötigt einen gültigen Humanoid-Avatar. Falls der ursprüngliche Controller noch fehlt, zuerst **Tools → Fractured → Build Body Motion** ausführen.
2. **Tools → Fractured → Build Vex Motion 02** richtet die elf Takes ein und erzeugt eine Kopie des bisherigen Controllers als `Vex_Combined.controller` unter `Assets/Fractured/VexMotion02`. Auf der Kopie werden acht Körperaktionen und die additive Ebene VexGrip ergänzt. Das Original bleibt erhalten.
3. Zum Test den kombinierten Controller dem Körper-Animator zuweisen. Apply Root Motion deaktivieren. Die Weltbewegung und das Grounding kommen aus der Spiellogik. Die Laufzeitklasse BodyMotion lädt bisher Vex_Body aus Resources und kennt nur 13 Namen. Für das Spiel muss sie den kombinierten Controller für Vex referenzieren und die neuen Aktionen ansteuern. Das Paket überschreibt keinen Projektcode.
4. Bei manueller Einrichtung Humanoid und Copy From Other Avatar mit dem Avatar von Vex verwenden. Root Transform Rotation, Position Y und XZ in die Pose backen. Ein Meter entspricht einer Unity-Einheit. Y oben, +Z vorwärts. Der Ursprung liegt zwischen den Füßen am Boden.

## Wiedergabe

- WalkBackward, StrafeLeft, StrafeRight, CrouchIdle, CrouchWalk und AirLoop sind Schleifen. Bewegungsrichtungen phasengleich überblenden. Bei CrouchWalk ist die Schrittperiode 1,4 s.
- Jump wechselt automatisch in AirLoop. Bei Bodenkontakt `animator.SetTrigger("VexLanded")` senden. Der Übergang in Land dauert 0,105 s. Die beiden ursprünglichen Clips bleiben unverändert.
- Dash ist ortsfest. Die Hüfte führt den Antritt. Der Unity-Schnitt liegt bei Frame 5,1 für 0,17 s. Der FBX-Take umfasst inklusive Reserve Frame 0 bis 6. Die Vorwärtsstrecke übernimmt der Motor.
- SelfHeal dauert 1,2 s. Die linke Hand liegt von Frame 14 bis 24 am Brustpanzer. Der vorgeschlagene Heilzeitpunkt liegt bei Frame 19. Das Paket ändert keine Lebenspunkte.
- Für Grip_Spark, Grip_Rift und Grip_Vesper72 ist Frame 0 die Idle-Referenz. Die additive Zielpose liegt auf Frames 1 bis 2. Die Ebene VexGrip gilt nur für Arme und Finger. Beispiel für die Rift

```csharp
int layer = animator.GetLayerIndex("VexGrip");
animator.Play("VexGrip.Grip_Rift", layer, 0f);
animator.SetLayerWeight(layer, 1f);
```

Für SelfHeal und freie Hände das Gewicht auf 0 setzen. Waffen in Unity separat montieren. Die CSV enthält Eventnamen, Framepositionen und Sekunden. Die Marker sind in den Blender-Aktionen vermerkt. Ereignisse in Unity über die eigene Spiellogik empfangen oder anhand der CSV einrichten. Keine automatischen Funktionsaufrufe.

## Prüfung und Vorschau

Im Blender Action Editor den Clip wählen und den Bereich laut CSV setzen. Die Ansichten zeigen Vex von vorn, von der Seite und von hinten. Waffen erscheinen nur in den Griffvorschauen. Die lokale Original-FBX wurde mit der Produktionsdatei von Body Motion 01 anhand von Knochenpositionen und Hierarchie abgeglichen. Der Abruf der GitHub-Binärdatei war nicht möglich. Der FBX-Reimport wurde in Blender geprüft. Unity-Import, Retargeting, Controller und Waffenmontage sind noch im Zielprojekt zu testen.
