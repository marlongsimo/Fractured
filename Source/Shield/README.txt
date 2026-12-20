FRACTURED · 05 · Persönlicher Schildgenerator
Blender 4.3.2, prozedural modelliert. 18 cm breit, 14 cm hoch, 5 cm tief. 2.364 Dreiecke.
Shield_Emitter ist die Mitte der flachen Kontaktseite. Die sechs geschlossenen Meshobjekte sind Mount (Halterung), Housing (Gehäuse), Cell_L und Cell_R (Kartuschen), Lens_L und Lens_R (Leuchtfenster). Die lokalen Ursprünge sitzen jeweils an der Aufnahme des Teils. L bezeichnet links aus der Rückansicht. Keine zusätzlichen Anker oder Animationsclips.

Montage an Vex
Das Gehäuse überbrückt die inneren Ränder der beiden Booster. Die Düsen bleiben frei. In der separaten Blender-Szene ist der Root am UpperChest-Knochen befestigt. Weltposition im Blender-Modell in A-Pose (0, 0.184588, 1.389) m, +Y zum Betrachter der Rückansicht, +Z oben. Das sind keine lokalen Knochenkoordinaten. In Unity am UpperChest befestigen und Fenster nach hinten ausrichten. Den Sitz bei Animationen noch testen.

Unity 6 Built-in
Die Ordner Models, Textures und Unity unter Assets/Shield ablegen. Tools > Fractured > Create Shield erzeugt ein separates Prefab. ShieldCells.SetPoints(int) mit dem aktuellen Schildwert aufrufen. 0 schaltet beide Fenster ab, 1 bis 25 aktiviert links, ab 26 leuchten beide. Die Anzeige nutzt pro Linse einen MaterialPropertyBlock. Das Unity-Skript wurde nicht in Unity ausgeführt. Spielmechanik, Bruchimpuls und Partikel sind nicht enthalten.

Texturen
Gemeinsamer 1024²-Atlas mit überlappenden UVs für gleiche Oberflächen. BaseColor und Emission in sRGB. Normal als Normal Map. MetalSmooth linear mit Metallic in R und Glätte in A. CellMask separat linear, R links und G rechts. Die Maske dient als Alternative für eigene Shader.

Prüfung
FBX in Blender rückimportiert und Maße, Bauteile, UV-Kanal und geschlossene Kanten geprüft. Preview/Range_10m.png zeigt von links nach rechts schwer, leicht und leer bei 1920 × 1080 und etwa 60 Grad horizontalem Sichtfeld. Abstand entlang der Blickachse 10 m. Keine Prüfung unter Bewegung oder mit Bloom.
