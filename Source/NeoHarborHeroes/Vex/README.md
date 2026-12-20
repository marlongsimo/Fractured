# VEX · Neo Harbor · Unity 6 Built-in

1. Den Ordner Assets ins Unity-Projekt kopieren. Die originalen PNGs unter `Assets/Resources/Vex/Vex_*.png` beibehalten. Die 2K-Texturen BaseColor und Emission bleiben sRGB, MetalSmooth linear und Normal eine Normal Map.
2. **Tools → Fractured → Harbor → Build Vex LOD** erzeugt ein separates Prefab mit einem gemeinsamen Skelett, LODGroup und einer Variante des ursprünglichen Materials. Vor dem Austausch im Spiel den Avatar in Rig → Configure prüfen. Die bestehende Figur und der bisherige Animator werden nicht automatisch ersetzt.
3. Die drei Meshes verwenden die erste UV-Ebene unverändert für das bisherige Material. TeamUV ist die zweite Ebene (Unity UV2, TEXCOORD1). Generate Lightmap UVs auslassen. Die UV-Inseln im Original überlappen sich. Deshalb enthält auch die mitgelieferte LOD0-Kopie den zweiten Kanal. Das bisherige Modell ohne diesen Kanal kann die Maske nicht direkt lesen.
4. Im optionalen Built-in-Shader **Team Mix** von 0 auf 1 setzen und **Team Color** wählen. Nur die beiden Brustlinien, quer verlaufende Streifen an den hinteren Modulen und die Schulterbänder wechseln die Farbe. Vex_TeamMask.png ist eine lineare 2048²-Graustufenmaske. Ohne Teamfarbe kann dasselbe bestehende Material auf allen Stufen bleiben. Wenn die Spiellogik das Material zur Laufzeit ersetzt, muss sie die Teamvariante zuweisen.

| Stufe | Dreiecke | Relative Bildschirmhöhe im Beispiel |
|---|---:|---:|
| Original mit TeamUV | 26.184 | ab 44 % |
| LOD1 | 19.996 | ab 19 % |
| LOD2 | 8.944 | ab 0,8 % |

Die Übergangswerte sind Startwerte. In Blender sind die vereinfachten Meshes zunächst ausgeblendet. Im Outliner genau eine Stufe sichtbar schalten. Alle teilen dieselbe Armature mit 52 Knochen und höchstens zwei Einflüssen je Vertex. Einheit Meter, Bezugspunkt zwischen den Sohlen. In Unity Y oben und +Z vorwärts.

In Preview stehen Original, LOD1 und LOD2 jeweils von links nach rechts. Die Hocke und Rifle-Aim verwenden Vex-Körperaktionen als Prüfreferenz. Die Rift ist kein Bestandteil der Lieferung. Getestet wurden Geometrie, UV-Kanäle, Gewichte und Knochenhierarchie beim Blender-Reimport. Unity selbst wurde nicht ausgeführt.
