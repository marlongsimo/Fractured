FRACTURED · Asset 06 · Spark
Blender 4.3.2 · Maßstab 1 m pro Einheit · 22 × 3,8 × 15 cm (Länge × Breite × Höhe)
8.180 Dreiecke mit eingesetztem Magazin. Das separate Spark_Magazine.fbx enthält dieselbe Geometrie mit 460 Dreiecken. Beide FBX-Dateien greifen auf die Texturen im Nachbarordner Textures zu.

UNITY 6 · BUILT-IN
Die Unterordner Models, Textures und Unity zusammen nach Assets/Spark kopieren. Tools > Fractured > Create Spark erstellt Material und Prefab mit +Z nach vorn und +Y nach oben. Der Editor-Code wurde nicht in Unity getestet. Falls das Einzelmagazin separat genutzt wird, dasselbe Spark-Material zuweisen. Das Magazin ist in Spark.fbx bereits eingesetzt.

HIERARCHIE UND ANKER
Der Ursprung liegt an Grip_R. Frame trägt die feste Silhouette. Grip_L ist die zweite Handposition. Beide müssen noch mit dem endgültigen Vex-Handrig kontrolliert werden.
Slide bewegt sich entlang der Längsachse. RearSight, FrontSight, SightRear und SightFront folgen dem Schlitten. Beide Visieranker liegen auf der gemeinsamen Sichtlinie. Muzzle markiert die Position für den visuellen Effekt am vorderen Ende. Eject ist der seitliche Partikelanker.
Trigger hat seinen Drehpunkt oben. Magazine und MagSocket teilen sich den oberen Einrastpunkt. Die Vorschau zeigt das Magazin entlang der geneigten Griffachse nach unten versetzt. Die Explosionsansicht ist eine reine Bauteilübersicht.
Blender-Achsen der Quelle sind +Y nach vorne und +Z nach oben. Bei der Animation die lokalen Achsen der Kinder verwenden.

TEXTUREN
Gemeinsames 2K-PBR-Material. BaseColor und Emission in sRGB, Normal als Normal Map, MetalSmooth linear mit Metallanteil in Rot und Glätte in Alpha. Wiederverwendete UV-Flächen für gleiche Materialien. Keine Teammarkierungen.
Gameplay-Vorgaben für die spätere Integration sind 12 Schuss, 0,28 s Schussintervall und 0,18 s Zielübergang. Bewegliche Teile und Anker sind vorbereitet. Keine Animationen, Hände oder Spiellogik enthalten.
