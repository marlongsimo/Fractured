FRACTURED · ASSET 09 · SITE PLATE
Blender 4.3.2 · Unity 6 Built-in · 1 Einheit = 1 m

Ein gemeinsames Modell für A und B
Der Ursprung liegt mittig am Boden. Das Modell hat 3,30 m Außendurchmesser und 1 cm Gesamthöhe. Acht Graphitsegmente mit elfenbeinfarbener Kante bilden RingBase (544 Dreiecke). Die 16 bernsteinfarbenen Leuchtfelder bilden LitSegments (192 Dreiecke). DecalPlane (2 Dreiecke) liegt am vorderen Innenrand und ist im Basismodell transparent. Gesamt 738 Dreiecke. Kein Boden, kein Collider, keine Animationen und keine zusätzlichen Anker. Der Kern in Preview/Core_Break.png dient ausschließlich dem Größenvergleich.

Unity
1. Models, Unity, Textures und Decals unter Assets/Site_Plate ablegen. Die relative Struktur beibehalten.
2. Nach dem Kompilieren Tools > Fractured > Create Site Plates ausführen. Das Editor-Skript für die Built-in Render Pipeline erzeugt die Prefabs Site_A, Site_B und Site_Blank sowie die Materialien in einem Kit-Ordner. Es wurde nicht im Unity-Editor getestet.
3. Das gewünschte Prefab auf einer ebenen Fläche mit Skalierung 1 platzieren. Die Richtung der Kennung durch Drehung des gesamten Prefabs um Y anpassen. Bei direktem FBX-Import ohne das Skript DecalPlane ausblenden oder ein transparentes Material zuweisen.
4. SiteRadius.ContainsXZ(position) prüft den horizontalen Abstand zur Kreismitte einschließlich des Randes bei 1,65 m. Die Prüfung umfasst keine Höhenbegrenzung. Auf mehrstöckigen Karten die gültige Ebene zusätzlich in der Spiellogik prüfen. Beim Auswählen zeigt ein Gizmo den Kreis. Die Spiellogik muss die Methode selbst aufrufen. Das Modell enthält keine physische Kollisionsfläche.
5. Die Unterbrechungen sind rein visuell. Der äußere Polygonzug liegt zwischen seinen Stützpunkten um maximal etwa 1,87 mm innerhalb des idealen Kreises. Die mathematische Radiusprüfung arbeitet unabhängig davon.

Grafiken und Texturen
Die beiden Kennungen sind eigenständig gezeichnete SVG-Pfade ohne Schriftabhängigkeit. Transparente PNGs in 1024 × 1024 liegen im selben Ordner. A trägt ein Dreieck, B zwei Querbalken. DecalPlane ist 84 × 84 cm groß, liegt 2 mm über Grund und hat eine eigene UV-Fläche von 0 bis 1. In der Blender-Datei ist sie ausgeblendet. Für eine eigene Variante im Outliner einblenden, die Render-Sichtbarkeit aktivieren und Farbe sowie Alpha der Kennung mit dem Decal-Material verbinden.
RingBase und LitSegments verwenden einen gemeinsamen 1K-Atlas. Die acht Segmente teilen sich die UV-Fläche. BaseColor und Emission in sRGB, Normal als Normal Map, MetalSmooth linear mit Metallic in Rot und Glätte im Alphakanal. LitSegments besitzt ein eigenes Material für unabhängige Helligkeit. Keine Teammaske.

Geprüft
FBX in Blender rückimportiert. Abmessungen, Objektanzahl, Ursprung, UVs und Texturauflösung geprüft. Die Sockel- und Lichtsegmente sind geschlossene Körper. Die Kennungsfläche ist absichtlich einseitig. Die Blender-Quelle enthält die vier PBR-Texturen. Die Kennungen liegen separat vor.
