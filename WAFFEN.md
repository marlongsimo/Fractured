# Fractured 0.9.4 · Waffen auf Neo Harbor

Mit **F** aus Core Break ins Training wechseln. Dabei geht der Matchstand verloren. **1**, **2** und **3** starten den Trainingslauf mit der gewählten Waffe neu. Rechtsklick halten zum Zielen, **R** zum Nachladen. Beim Magazinwechsel bleibt die Restmunition erhalten. Ist die Reserve leer, gibt es bis zum Neustart oder zur nächsten Runde keinen Nachschub.

| Taste | Waffe | Feuerart | Schuss/min | Magazin + Reserve | Nachladen | Anvisieren |
|---|---|---|---:|---:|---:|---:|
| 1 | Spark | 32 | 32 | 29 | 23 | 19 | 17 | 17 |
| Rift | 20 | 16 | 14 | 11 | 9 | 8 | 8 |
| Vesper72 | 23 | 23 | 23 | 23 | 20 | 18 | 17 |

Zwischen den Stützpunkten fällt der Schaden linear. Jenseits von 60 m gibt es keinen Treffer.

## Zeit bis zur Eliminierung (TTK)

Alle starten mit 200 LP. Die Tabelle gilt auf 10 m ohne Deckung, vom ersten bis zum tödlichen Treffer bei maximaler Feuerrate. Jeder Schuss trifft dieselbe Zone. Die Vesper72 feuert automatisch. Alle Zeiten in Sekunden.

| Waffe | Zone | Schaden | Ohne Schild | +25 | +50 |
|---|---|---:|---:|---:|---:|
| Spark | Körper | 32 | 1,674 | 1,953 | 1,953 |
| Spark | Kopf ×1,85 | 59 | 0,837 | 0,837 | 1,116 |
| Rift | Körper | 20 | 0,675 | 0,825 | 0,900 |
| Rift | Kopf ×1,50 | 30 | 0,450 | 0,525 | 0,600 |
| Vesper72 | Körper | 23 | 0,800 | 0,900 | 1,000 |
| Vesper72 | Kopf ×1,75 | 40 | 0,400 | 0,500 | 0,600 |

Die TTK ergibt sich aus (benötigte Treffer − 1) × 60 / Schuss pro Minute. Der erste Treffer zählt bei Sekunde null. Bei der Spark reichen acht Körpertreffer für beide Schildstufen, weil sie zusammen 256 Schaden verursachen.

**Kopfschüsse einstellen.** In der jeweiligen Datei unter `Assets/Resources/Weapons/` den Wert `head` ändern, etwa `"head": 1.75` in `Vesper72.json`. Unity liest die Profile beim Start ein. Der Multiplikator gilt für Kopf und Sensor. Das Spiel rundet erst nach Anwendung von Distanz, Trefferzone und Deckung auf ganze Schadenspunkte.

## Präzision und Treffer

- Im Stand durch das Visier ist die Streuung am kleinsten. Hüftfeuer, Bewegung, Sprünge und längere Feuerstöße vergrößern sie. Jede Waffe hat ein eigenes seitliches Rückstoßmuster.
- Die Vesper72 reduziert das normale Bewegungstempo um 5 %. Gehen, Sprinten und geducktes Gehen bzw. Zielen ergeben damit 3,8 / 6,65 / 1,71 m/s.
- Rumpf und Bauch einfach, Arme mit Faktor 0,85 und Beine mit 0,75. Relay nutzt seine vorhandenen Bauteile als Trefferzonen. In Core Break folgen 13 Trefferkapseln pro KI-Held den Körperknochen.
- Spark bremst um 12 % für 0,20 s, Rift um 18 % für 0,25 s und Vesper72 um 28 % für 0,35 s. Die Wirkung klingt in der zweiten Hälfte ab. Ein aktiver Schild halbiert die Stärke auch beim Treffer, der ihn zerstört. KI-Helden verwenden Waffenprofile, Entfernung und eine vereinfachte Kopf- und Körperberechnung. Relay feuert im Training weiter den Laser.
- Durch ein markiertes Glaselement (Rail_2) bleiben 65 % bei Spark, 60 % bei Rift und 80 % bei Vesper72. Nur die Vesper72 durchschlägt die markierte Kiste (Crate_1) mit 55 % Restschaden. Ein zweites Hindernis, massive Wände und Container stoppen den Schuss. Die Entfernung zählt ab der Kamera.

## Werte anpassen

Die drei JSON-Dateien unter `Assets/Resources/Weapons/` bearbeiten und Play neu starten. Für jeden Eintrag in `metres` gehört ein Wert an dieselbe Position in `damage`. Die Entfernungen müssen aufsteigen. `range` begrenzt die Schussweite. `rpm` bestimmt die maximale Feuerrate. `pattern` und `drift` regeln den seitlichen Rückstoß, `rise` den Hochschlag. `hip` und `aimed` sind Kegelhalbwinkel in Grad.

`modes` enthält die verfügbaren Feuerarten. Für `Burst` steuern `burstSize` und `burstPause` die Salve. Für spätere Waffen sind `Bolt` mit Repetierzeit `cycleSeconds` und `Charge` mit Ladezeit `chargeSeconds` und maximalem Schadensfaktor `chargeFactor` vorbereitet. Beide sind bisher nur in Logiktests belegt.

### Magazinwechsel in der Ego-Perspektive

[Blender-Vorschau mit VEX und Rift](Media/Rift-Magazinwechsel.mp4)

Bei Spark, Rift und Vesper72 löst die linke Hand das Magazin und wirft es nach links. Die Finger öffnen sich, die Hand greift unterhalb des Bildausschnitts zum Gürtel und führt das Ersatzmagazin zum Schacht. Der Flug ist ein visueller Effekt in der Waffenkamera. Am Boden bleiben keine Magazine liegen. Teilmagazine kosten weiterhin nur die nachgefüllten Patronen.

Die Animation folgt der pausierbaren Spielzeit. Die Abwurfbewegung liegt bei 37 %, der Griff zum Ersatzmagazin bei 54 % der jeweiligen Nachladezeit. Im Training mit allen drei Helden prüfen, auch bei automatischem Nachladen, Rundenneustart und Pause.

### Logiktests mit Python 3 und Mono

Im Projektordner ausführen. Die Tests verwenden die aktuellen JSON-Werte. Bei Änderungen am Balancing die erwarteten Ergebnisse in Source/CheckWeapons.cs mitprüfen.

```sh
python3 Source/CheckWeapons.py > /tmp/WeaponRunner.cs
mcs -r:System.Numerics Assets/HarborBrain.cs Assets/CoreBreak.cs -out:/tmp/check93.exe Assets/HitSlow.cs Assets/WeaponProfile.cs Assets/WeaponState.cs Assets/ReloadMotion.cs Assets/LyraHeal.cs Source/CheckWeapons.cs /tmp/WeaponRunner.cs Assets/HeroId.cs Assets/HeroCombat.cs Assets/LyraGuard.cs Assets/ReconRules.cs
mono /tmp/check93.exe
```

Im Unity-Editor zusätzlich die Visierpositionen, den Magazinwechsel, den Wechsel mit B und Treffer durch Glas und Kiste aus mehreren Winkeln prüfen. Diese Szenentests stehen noch aus.
