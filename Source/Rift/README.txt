FRACTURED · Asset 07 · RIFT
Blender 4.3.2 · Maßstab 1 m pro Einheit
48 cm lang, 7 cm breit, 24 cm hoch · 17.688 Dreiecke mit Magazin

Unity 6 · Built-in
Die Unterordner Models, Textures und Unity unter Assets/Rift ablegen. Nach der Kompilierung Tools > Fractured > Create Rift wählen. Das Editor-Skript erstellt ein Material und ein Prefab mit +Z nach vorn und +Y nach oben. Es wurde nicht im Unity-Editor getestet. Bei Nutzung des Einzelmagazins dasselbe Material zuweisen. Das Magazin ist im Hauptmodell bereits eingesetzt.

Objekte und Drehpunkte
Receiver ist das Gehäuse. Der Ursprung liegt bei Grip_R. Stock sitzt am Gehäuseübergang, FrontShroud am vorderen Anschluss. Die drei abgerundeten Kühlöffnungen pro Seite sind als dunkle, eingefasste Vertiefungen dargestellt. Trigger hat einen oberen Drehpunkt. Bolt ist separat entlang der Längsachse verschiebbar. Optic sitzt mittig mit freiem Sichtfenster ohne Absehen. Magazine hat seinen Ursprung am oberen Ende und ist zusätzlich als Rift_Magazine.fbx mit 1.256 Dreiecken enthalten.

Die sieben Anker
Grip_R und Grip_L sind die Handpositionen. Die 9,5 cm lange Auflage für die Stützhand beginnt vor dem Magazinschacht. Die konkrete Handpose am Vex-Rig muss noch abgestimmt werden.
MagSocket und der Ursprung von Magazine liegen in eingesetzter Position übereinander. Muzzle und Eject markieren Positionen für visuelle Effekte. SightRear und SightFront liegen in der freien Öffnung von Optic und folgen diesem Objekt. Blender-Quelle mit +Y nach vorne und +Z nach oben. Die Vorschaubilder zeigen das Spielmodell ohne Hände.

Material und Texturen
Ein gemeinsamer 2K-Atlas im Farbschema der Spark. Wiederverwendete UV-Flächen für gleiche Materialien. BaseColor und Emission in sRGB, Normal als Normal Map. MetalSmooth linear mit Metallic in R und Glätte in A. Keine Teammarkierungen.
Die beiden FBX-Dateien verwenden relative Verweise auf den Ordner Textures. Die Blender-Quelle enthält die Texturen eingebettet.

Spielprofil laut Spezifikation
32 Schuss, Schussintervall 0,075 s, Zielübergang 0,20 s. Das Modell ist für Animationen vorbereitet. Clips, Spiellogik und dynamisches Fadenkreuz sind nicht enthalten.
