# Fractured 0.9.3 · Waffen auf Neo Harbor

Mit **F** aus Core Break ins Training wechseln. Dabei geht der Matchstand verloren. **1**, **2** und **3** starten den Trainingslauf mit der gewählten Waffe neu. Rechtsklick halten zum Zielen, **R** zum Nachladen. Beim Magazinwechsel bleibt die Restmunition erhalten. Ist die Reserve leer, gibt es bis zum Neustart oder zur nächsten Runde keinen Nachschub.

| Taste | Waffe | Feuerart | Schuss/min | Magazin + Reserve | Nachladen | Anvisieren |
|---|---|---|---:|---:|---:|---:|
| 1 | Spark | Halbautomatik | 215 | 12 + 36 | 1,4 s | 0,18 s |
| 2 | Rift | Automatik | 800 | 32 + 96 | 1,8 s | 0,20 s |
| 3 | Vesper72 | Automatik oder Dreiersalve | 600 | 24 + 72 | 2,1 s | 0,24 s |

Mit **B** im Gefecht die Feuerart der Vesper72 wechseln. In der Kaufphase wählen Angreifer damit Ziel B. Ein Klick löst eine Salve aus, auch wenn du sofort loslässt. Die Schüsse kommen im Abstand von 0,10 s. Danach verlängert sich der normale Schussabstand um 0,18 s. Jede neue Salve braucht einen neuen Klick.

## Körperschaden ohne Deckung

| Waffe | 0–12 m | 15 m | 20 m | 30 m | 40 m | 50 m | 60 m |
|---|---:|---:|---:|---:|---:|---:|---:|
| Spark | 36 | 36 | 32 | 25 | 20 | 18 | 18 |
| Rift | 22 | 17 | 15 | 12 | 10 | 9 | 9 |
| Vesper72 | 25 | 25 | 25 | 25 | 22 | 20 | 18 |

Zwischen den Stützpunkten fällt der Schaden linear. Jenseits von 60 m gibt es keinen Treffer. Die Werte sind ein erster Entwurf für Neo Harbor.

**Balancing im Nahkampf.** Bei 100 LP ohne Schild braucht die Rift fünf Körpertreffer und die Vesper72 vier. Vom ersten bis zum letzten Treffer vergehen bei beiden idealerweise 0,30 s. Mit 25 Schildpunkten dauert es bei der Rift 0,375 s und bei der Vesper72 0,40 s. Ab 15 m braucht die Rift schon gegen 100 LP sechs Treffer. Im Spieltest prüfen, ob der Vorteil durch das schnellere Anvisieren der Rift im Nahkampf ausreicht.

## Präzision und Treffer

- Im Stand durch das Visier ist die Streuung am kleinsten. Hüftfeuer, Bewegung, Sprünge und längere Feuerstöße vergrößern sie. Jede Waffe hat ein eigenes seitliches Rückstoßmuster.
- Die Vesper72 reduziert das normale Bewegungstempo um 5 %. Gehen, Sprinten und geducktes Gehen bzw. Zielen ergeben damit 3,8 / 6,65 / 1,71 m/s.
- Kopf oder Sensor zählt doppelt, Rumpf und Bauch einfach, Arme mit Faktor 0,85 und Beine mit 0,75. Relay nutzt seine vorhandenen Bauteile als Trefferzonen. Menschliche Gegner mit separaten Körperzonen stehen noch aus.
- Spark bremst um 12 % für 0,20 s, Rift um 18 % für 0,25 s und Vesper72 um 28 % für 0,35 s. Die Wirkung klingt in der zweiten Hälfte ab. Ein aktiver Schild halbiert die Stärke auch beim Treffer, der ihn zerstört. Bots feuern weiter ihren bisherigen Laser.
- Durch ein markiertes Glaselement (Rail_2) bleiben 65 % bei Spark, 60 % bei Rift und 80 % bei Vesper72. Nur die Vesper72 durchschlägt die markierte Kiste (Crate_1) mit 55 % Restschaden. Ein zweites Hindernis, massive Wände und Container stoppen den Schuss. Die Entfernung zählt ab der Kamera.

## Werte anpassen

Die drei JSON-Dateien unter `Assets/Resources/Weapons/` bearbeiten und Play neu starten. Für jeden Eintrag in `metres` gehört ein Wert an dieselbe Position in `damage`. Die Entfernungen müssen aufsteigen. `range` begrenzt die Schussweite. `rpm` bestimmt die maximale Feuerrate. `pattern` und `drift` regeln den seitlichen Rückstoß, `rise` den Hochschlag. `hip` und `aimed` sind Kegelhalbwinkel in Grad.

`modes` enthält die verfügbaren Feuerarten. Für `Burst` steuern `burstSize` und `burstPause` die Salve. Für spätere Waffen sind `Bolt` mit Repetierzeit `cycleSeconds` und `Charge` mit Ladezeit `chargeSeconds` und maximalem Schadensfaktor `chargeFactor` vorbereitet. Beide sind bisher nur in Logiktests belegt.

### Logiktests mit Python 3 und Mono

Im Projektordner ausführen. Die Tests verwenden die aktuellen JSON-Werte. Bei Änderungen am Balancing die erwarteten Ergebnisse in Source/CheckWeapons.cs mitprüfen.

```sh
python3 Source/CheckWeapons.py > /tmp/WeaponRunner.cs
mcs -out:/tmp/check93.exe Assets/HitSlow.cs Assets/WeaponProfile.cs Assets/WeaponState.cs Source/CheckWeapons.cs /tmp/WeaponRunner.cs
mono /tmp/check93.exe
```

Im Unity-Editor zusätzlich die Visierpositionen, den Magazinwechsel, den Wechsel mit B und Treffer durch Glas und Kiste aus mehreren Winkeln prüfen. Diese Szenentests stehen noch aus.
