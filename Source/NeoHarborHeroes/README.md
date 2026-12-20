# Neo Harbor – Lieferungen für die Außenansicht

Die Pakete liegen zur Prüfung außerhalb des Unity-Ordners Assets. In 0.11.0 bleiben die bisherigen Figuren und Controller aktiv.

| Paket | Geprüft in Blender 4.3.2 | Nächster Schritt |
|---|---|---|
| [VEX](Vex/README.md) | 26.184, 19.996 und 8.944 Dreiecke, 52 Knochen und zwei UV-Kanäle pro Stufe | Teammaske und Stufenwechsel in Unity testen. Die zusätzlichen Bewegungsclips fehlen noch. |
| [Lyra](Lyra/README.md) | 16 Takes mit den Framebereichen der CSV | Heildrohne und Schutzimpuls an die Gesten koppeln. |
| [Pulse](Pulse/README.md) | 16 Takes mit den Framebereichen der CSV | Sensorplatzierung, Schuss und Antenne in Unity prüfen. |

Für eine Wiederholung aus dem Projektordner `blender -b --factory-startup --disable-autoexec --python-exit-code 1 -P Source/NeoHarborHeroes/check.py` ausführen.
