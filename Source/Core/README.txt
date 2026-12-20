FRACTURED · ASSET 08 · CORE BREAK
Core_Device · Blender 4.3.2 · Maßstab 1 m pro Einheit
Aktiv 45 × 45 × 85 cm inklusive Füßen, 9.692 Dreiecke. Der Ursprung liegt mittig am Boden. Das Bedienfeld markiert die Vorderseite. Der Kristall schwebt zwischen zwei offenen, gegenläufigen Ringen. Die drei weißen Rippen sind fest mit der Base verbunden.

Dateien und Posen
Models/Core_Device.fbx enthält den aufgestellten Kern als statisches Modell.
Models/Core_Device_Animated.fbx enthält dieselben zehn Objekte mit einer gebackenen Zeitleiste. Nur eine der beiden Varianten gleichzeitig platzieren.
In Source/Core_Device.blend aus dem Blender-ZIP liegen beide Posen in einer Szene. Bild 0 zeigt den eingeklappten Kern und Bild 60 die aktive Pose. Die Datei öffnet bei Bild 60.

Zeitleiste bei 30 Bildern pro Sekunde
0–60      Plant        2 s   Die vier Füße klappen aus und der Kristall steigt an.
60–120    ActiveLoop   2 s   Die Ringe laufen gegenläufig. Kristall und FX_Origin schweben gemeinsam. Rotationssymmetrie sorgt für optisch gleiche Endlagen.
120–240   Defuse       4 s   Die Ringe bremsen und die Füße werden eingeklappt.
240–300   Cancel       2 s   Beispiel für abgebrochenes Platzieren mit Rückkehr in die Transportpose. Die Abbruchdauer war frei wählbar.

Objekte und Anker
Base hält den Sockel, die drei Rippen und die obere Kappe. Foot_01 bis Foot_04 drehen an ihren eigenen Gelenken um 104 Grad. Ring_Top und Ring_Bottom liegen auf derselben Hochachse. Crystal hat den Ursprung mittig. Panel und StatusLight sind separate Objekte. UsePoint liegt vor dem Bedienfeld, FX_Origin folgt dem Kristall und Audio_Origin sitzt am Sockel.

Unity 6 · Built-in
Die Verzeichnisse Models, Textures und Unity unter Assets/Core ablegen. Tools > Fractured > Create Core erzeugt Material und zwei Prefabs, stellt die Vorderseite auf +Z und legt die vier Clipbereiche für die animierte FBX fest. Für das laufende Spiel die Clips mit dem eigenen Animator Controller verbinden. Kein automatischer Ablauf. Der 30-s-Timer, der tatsächliche Abbruchzeitpunkt, Audio, Partikel, Lichtimpulse und Druckwelle bleiben im Spiel. Der Unity-Import wurde nicht im Editor getestet.

Material
Gemeinsames 2K-PBR-Material. BaseColor und Emission in sRGB, Normal als Normal Map. MetalSmooth linear mit Metallic im Rotkanal und Glätte im Alphakanal. Wiederverwendete UV-Flächen, keine Teamfärbung. Keine eingebrannten Licht- oder Schlagschatten. Die FBX-Dateien referenzieren den benachbarten Ordner Textures. Die Blender-Quelle enthält die Texturen eingebettet.

Platzierung
In der aktiven Endpose sind es exakt 45 cm Breite und Tiefe. Während des Schwenkens ergeben sich im Rückimport über 301 Bilder maximal 48,73 cm. Als Platzierungsprüfung empfehlen sich 50 × 50 cm freie Fläche in lokalen Geräteachsen, bei Drehung als mitgedrehte Box.
