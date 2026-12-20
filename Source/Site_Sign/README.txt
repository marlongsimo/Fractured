FRACTURED · ASSET 10 · NEO HARBOR
Blender 4.3.2 · Unity 6 Built-in · 1 Einheit = 1 m

Ein gemeinsames Schild, sechs Richtungen
Das neutrale Site_Sign.fbx ist 1,50 m breit, 1,00 m hoch und 0,06 m tief. 800 Dreiecke verteilen sich auf Frame (396), Display (28), Clamp_L und Clamp_R (je 144) sowie EdgeLight (88). Der Ursprung liegt hinten mittig an der Wand. Die Anzeige ist 1 cm gegenüber dem Rahmen zurückgesetzt. Keine Anker, Animationen, Pfosten oder Collider. Die sichtbare Fläche hat eine eigene ungespiegelte UV-Insel.

Unity
Models, Textures, Graphics und Unity unter Assets/Site_Sign ablegen. Nach der Kompilierung Tools > Fractured > Create Site Signs wählen. Das Editor-Skript soll je ein Prefab für A und B mit Left, Straight und Right sowie eine neutrale Version erstellen. Ein neuer Kit-Ordner enthält die Materialien und Prefabs. Bei einer Wiederholung bleiben bestehende Varianten erhalten. Die positive Z-Achse des Prefabs zeigt von der Wand weg. Zum Wechseln der Richtung nur das Material des Display-Objekts tauschen. Der Code und der Display-Shader wurden nicht in Unity getestet.

Blender
Die Quelle öffnet sich ohne Beschriftung. Display auswählen und in den Materialeigenschaften anstelle von Display_Matte das gewünschte Material wählen, etwa B_Left. Die vier Texturkarten und sechs Anzeigen sind eingebettet. Für eigene Kennungen das SVG-Format einschließlich der transparenten Ränder beibehalten. Im quadratischen 1024er Bild liegt das sichtbare Rechteck mittig und nutzt rund 652 Pixel Höhe. Die Anzeige wird im Modell unverzerrt dargestellt.

Gestaltung
A mit Dreieck, B mit zwei Querbalken. Die Buchstaben wurden als Pfade von den FRACTURED-Bodenringen übernommen. Die Pfeile sind separat gezeichnet. Geradeaus ist ein Pfeil nach oben. Jede Variante liegt als SVG und transparente PNG in 1024 × 1024 vor. Rahmen und Kantenlicht nutzen einen 1K-Atlas. BaseColor, Emission und Grafiken in sRGB, Normal als Normal Map, MetalSmooth linear mit Metallic in R und Glätte in A.

Prüfung
Das Modell wurde in Blender rückimportiert. Maße, Ursprung, fünf geschlossene Meshes, Normalen, doppelte Punkte und die UV-Richtung der Anzeigefläche wurden geprüft. Preview/Read_15m.png und Read_25m.png sind unvergrößerte mittige Ausschnitte bei 1920 × 1080 und 90 Grad horizontalem Sichtfeld. Kameraabstand senkrecht zur Displayebene 15 beziehungsweise 25 m. Sichtbare Schildbreite etwa 96 beziehungsweise 58 Pixel. Frontal waren Buchstaben und Pfeile unterscheidbar. Die kleinen Zusatzzeichen verlieren auf 25 m an Klarheit. Bewegungsunschärfe, schräge Blickwinkel und die Beleuchtung in Unity wurden nicht getestet.
