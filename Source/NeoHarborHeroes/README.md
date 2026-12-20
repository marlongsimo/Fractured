# Neo Harbor – Lieferungen für die Außenansicht

Hier liegen die Lieferungen als Referenz. 0.12.0 verwendet die VEX-Modelle und die Teammaske unter Assets/Resources/Vex sowie die Animationen unter Assets/Fractured/Harbor. Die enthaltenen separaten Editor-Helfer sind für die Spielversion nicht erforderlich.

| Paket | Geprüft in Blender 4.3.2 | Nächster Schritt |
|---|---|---|
| [VEX](Vex/README.md) | 26.184, 19.996 und 8.944 Dreiecke, 52 Knochen und zwei UV-Kanäle pro Stufe | Teammaske und Stufenwechsel in Unity testen. Die zusätzlichen Bewegungsclips stammen aus [Motion 02](../VexMotion02/README.md). |
| [Lyra](Lyra/README.md) | 16 Takes mit den Framebereichen der CSV | Kontaktzeitpunkte der Gesten im Spiel prüfen. |
| [Pulse](Pulse/README.md) | 16 Takes mit den Framebereichen der CSV | Sensorplatzierung, Schuss und Antenne in Unity prüfen. |

Für eine Wiederholung aus dem Projektordner `blender -b --factory-startup --disable-autoexec --python-exit-code 1 -P Source/NeoHarborHeroes/check.py` ausführen.
