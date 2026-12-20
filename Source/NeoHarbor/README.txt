FRACTURED   /   ASSET 04
NEO HARBOR   ·   Erde, 2080

UNITY
Den gesamten Assets-Ordner in das Projekt übernehmen. Die Verzeichnisnamen beibehalten, damit die FBX-Dateien ihre gemeinsam genutzten Texturen finden. Im Unity-Editor nach der Kompilierung Tools > Fractured > Create NeoHarbor aufrufen. Das Skript erzeugt in einem neuen Kit-Ordner 33 einzelne Prefabs, zwei Materialien und NeoHarbor_Demo.prefab. Das Demo-Prefab in eine beleuchtete Szene ziehen. Die vorhandene Szene bleibt beim Erzeugen unangetastet. Für URP und Built-in vorgesehen, nicht im Unity-Editor getestet.

RASTER UND PIVOTS
1 Einheit = 1 m. 2 m für das Bodenraster, 0,5 m für kleine Requisiten und 90 Grad für Drehungen. Die Bodenplatten sind 20 cm stark und ihr Ursprung liegt mittig auf der begehbaren Oberfläche. Bei den Treppen liegt der Ursprung unten mittig an der ersten Stufe. Die anderen Kernmodule stehen mit ihrer unteren Mitte auf dem Raster. Bei Light_1 ist der Mastfuß der Drehpunkt. Masse.csv enthält die Messwerte nach FBX-Rückimport in Blender mit Z als Höhe.

26 KERNMODULE
Floor 1–4   ·   Keramik, Richtungspfeile, Rost, Energieplatte   ·   2 × 2 m
Wall 1–4   ·   Paneel, Fenster, Warnstreifen, Lüftung   ·   4 × 4 m
Container 1–3   ·   Orange, Weiß, Nachtblau   ·   6 × 3 × 3 m
Crate 1–3   ·   Kreuzstrebe, Energie, Transport   ·   1 m Kantenlänge
Cover 1–3   ·   Keramikschild, Warnbake, Energieriegel   ·   2 × 1 × 1 m
Stair 1–2   ·   Geschlossen und offen   ·   2 m breit, 4 m horizontal, 2 m hoch
Door 1–2   ·   Geschlossen und offener Rahmen   ·   3 × 3 m, statisch
Rail 1–2   ·   Metall und Glas   ·   2 m lang, 1,10 m hoch
Light 1–3   ·   Mast, Leuchtleiste, Poller   ·   emissiv, ohne dynamische Lichtquellen

7 KULISSENMODULE
Quay, Sea, Gantry, Freighter sowie Skyline 1–3. Das Beispiel zeigt einen 40 × 32 m großen Kai mit zwei erhöhten Positionen. Meer, Frachter und Hochhäuser sind Hintergrundobjekte ohne Collider. Für das Spiel fehlen noch Spawnpunkte, Kartengrenzen, Spielregeln und Balancing. Der Kran und das Schiff sind statisch. Die beiden Türen zeigen alternative Zustände.

MATERIALIEN
Harbor verwendet einen gemeinsamen 2048 × 2048 großen PBR-Atlas mit wiederverwendeten UV-Flächen. MetalSmooth enthält Metallic in Rot und Smoothness im Alphakanal. Alternativ sind Metallic und Roughness einzeln enthalten. Lagoon ist transparentes Glas. Für gebackene Beleuchtung einen separaten Lightmap-UV-Kanal erzeugen.
