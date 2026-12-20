FRACTURED   /   PULSE   /   Bewegungsmelder und Scanprojektil
Unity 6 Built-in • Blender 4.3.2 • 1 Einheit = 1 Meter

Den Ordner Assets ins Projekt übernehmen. Tools > Fractured > Create Pulse Gear erzeugt die zwei Prefabs mit Materialzuweisungen. +Y oben und +Z vorwärts. In Blender ist die Vorderseite −Y. Die Orientierung der Unity-Prefabs ergibt sich aus der Position von ScanOrigin. Das Editor-Skript und die Laufzeitsteuerung sind in Unity noch nicht getestet.

11   Pulse_Sensor.fbx   2.504 Dreiecke   1K
22 × 22 × 14 cm im ausgeklappten Zustand. Ursprung auf Bodenhöhe im Zentrum des Geräts. Hub, drei Füße Foot_01 bis Foot_03 mit eigenen Scharnieren, ScannerHead mit Drehpunkt in der Hochachse und Indicator. ScanOrigin sitzt mittig an der Linse. PulseSensor.cs am generierten Prefab steuert die Stellung zur Laufzeit. folded = 0 ist einsatzbereit, folded = 1 ist eingeklappt. yawDegrees dreht den Kopf relativ zur Ausgangslage. Alternativ enthält Pulse_Sensor_Fold.fbx beide Stellungen in einem Take von 0,8 s. In der Blender-Datei entsprechen Frame 1 und 25 den Endlagen. Zum Ausklappen rückwärts abspielen. Die Scharniersteuerung und den Animationsclip nicht gleichzeitig auf dieselben Füße anwenden.
Bei der Kontrolle in Blender wurden fünf Stellungen des FBX-Clips gegen den Sensorkopf geprüft. Die Bilder Sensor_Light und Sensor_Dark zeigen die Lesbarkeit auf hellem und dunklem Untergrund.

12   Pulse_Probe.fbx   1.084 Dreiecke   512²
Länge 16 cm, Durchmesser 4 cm. Ursprung in der Mitte. Body, SensorCap, StatusRing und drei feste Finnen Fin_01 bis Fin_03. ScanOrigin an der Spitze und TrailOrigin am Heck. Die Ausrichtung im Unity-Prefab folgt der Längsachse von TrailOrigin zu ScanOrigin. Die Kappe hat ein eigenes durchscheinendes Material.
Scanwelle, Spur, Erkennungslogik, Flug und Treffer werden im Spiel ergänzt. Die Dateien enthalten keine dieser Spieleffekte.

PBR-PNGs mit wiederverwendeten UV-Flächen. BaseColor und Emission sRGB. Normal als Normal Map. MetalSmooth linear mit R Metallanteil und A Glätte. Separate Metallic- und Roughness-PNGs für alternative Shader. Modelle und Anker wurden in Blender reimportiert und die Maße geprüft.
