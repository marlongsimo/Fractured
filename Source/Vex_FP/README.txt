FRACTURED   /   VEX   /   FIRST PERSON
Blender 4.3.2 • Unity 6 Built-in • 1 Einheit = 1 m

Unity
Den Ordner Assets aus dem Unity-ZIP ins Projekt übernehmen. Tools > Fractured > Create Vex_FP ausführen. Der Editor-Helfer erzeugt ein Standard-Material, teilt die Motion-FBX gemäß Clips.csv auf und erstellt Controller und Prefab. Das separate Armpaar verwendet Generic, da das vollständige Humanoid-Skelett fehlt. Kein Root Motion. Die statische Vex_FP_Arms.fbx enthält die offene Bindepose. Für Animationen Vex_FP_Arms_Motion.fbx verwenden.
Prefab als Kind einer Viewmodel-Kamera positionieren, lokale Position und Rotation null, Skalierung eins. +Z vorwärts, +Y oben. Empfohlene Kamera 16:9, vertikales Sichtfeld 45,7°, Near Clip 0,01 m. Bei größerem Sichtfeld können insbesondere beim Zielen mit der Vesper72 Oberarmenden sichtbar werden. Für andere Seitenverhältnisse separat testen.

Steuerung
Der Controller startet in Grip_Rift. Aus dem Spiel z. B. GetComponentInChildren<Animator>().CrossFadeInFixedTime("Base Layer.Aim_Rift", 0.05f) aufrufen. Aim hält die Endpose. Zum Absetzen wieder in Grip_Rift überblenden. Reload endet in Griffhaltung. Spielzustände, Übergänge, Munitionswechsel und Waffensteuerung bleiben im Spielcode.
30 fps, Framegrenzen einschließlich, siehe Clips.csv. Open, Fist, MagazineGrip und drei Grip-Posen. Aim und Reload je Waffe. Gewählte Dauer in Sekunden für Aim / Reload
Spark      0,200 / 1,600
Rift       0,200 / 1,800
Vesper72   0,233 / 2,000
Tempo bei abweichenden Spielzeiten über State Speed anpassen.

Montage
Ursprung am Kamerapunkt. WeaponSocket führt die Waffe, MagazineTarget beschreibt den Referenzpunkt des Magazins. Beide sind animierte Hilfsobjekte. Griff der Waffe am Socket ausrichten. Blender-Referenz +Y vorwärts, +Z oben. Spark und Rift mit dem ursprünglichen FBX-Ursprung auf den Socket setzen. Vesper72 im Blender-Koordinatensystem lokal um Z +90° drehen und (0, 0.116, 0.073) m versetzen. In Unity Achsen des importierten Waffen-Prefabs kontrollieren. Für den Magazinwechsel das separate Magazin etwa von 20 bis 81 Prozent des Reload-Clips am MagazineTarget mit beibehaltenem Montageversatz führen. Waffen sind nur in den Prüfbildern enthalten.

Blender
Vex_FP_Arms.blend enthält gepackte Texturen und eine synchronisierte Zeitleiste mit Markern ab Frame 0. Separate Aktionen je Clip ab 0 im Action Editor. Für die Anker die jeweils gleichnamige Aktion mit Präfix WeaponSocket_ bzw. MagazineTarget_ mitwechseln. Die Hilfsobjekte sind im Viewport ausgeblendet.

Aufbau und Abnahme
Aus Vex.fbx (1,85 m) abgeleitet. Pro Seite 25,93 cm Unterarm und 18,18 cm Hand. Armature mit je 18 Knochen, davon drei pro Finger einschließlich Daumen. Arms 16.972 Dreiecke, Cuff_L und Cuff_R je 808, WristLight_L und WristLight_R je 188. Insgesamt 18.964. Manschetten und Lichtleisten starr am jeweiligen LowerArm.
2K-PNGs aus dem Vex-Atlas. BaseColor und Emission sRGB, Normal als Normal Map, MetalSmooth linear (R Metall, A Glätte). Metallic und Roughness separat für andere Shader.
FBX in Blender reimportiert, Gewichte, geschlossene Kanten und Knochen geprüft. Kameratest der Armabschlüsse bei 16:9 für Frames 15–216. Prüfbilder im Blender-ZIP. Unity-Editor und Laufzeit nicht getestet. Griff und Nachladen sind erste Passungen. Bei eigenen Waffenoffsets, Übergängen und schnellen Magazinbewegungen auf Fingerkontakte und Durchdringungen prüfen.
