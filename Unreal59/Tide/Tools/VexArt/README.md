# VEX · Cinematic Stylized Realism

Der Entwurf zeigt VEX in der Abenddämmerung von Neo Harbor. Die Studioaufnahmen zeigen den tatsächlich exportierten Körper mit dem neuen Gesicht. Sie verwenden ein eigenes Lichtsetup in Blender 4.3.2. Die Beleuchtung und der Materialimport in Unreal sind noch zu prüfen.

| Datei in Tide/Preview | Inhalt |
|---|---|
| [Vex_Cinematic.png](../../Preview/Vex_Cinematic.png) | KI-Konzeptzeichnung, vom bisherigen VEX abgeleitet |
| [Vex_Studio.png](../../Preview/Vex_Studio.png) | Blender-Aufnahme des Verbündeten |
| [Vex_Orange.png](../../Preview/Vex_Orange.png) | Blender-Aufnahme des Gegners |
| [Vex_Studio.blend](../../Preview/Vex_Studio.blend) | Körper, Skelett, eingebettete Texturen, Studiolichter und Kamera |

## Spielmodell

1,849 m inklusive Haaren, 51.024 Dreiecke am Körper und 18.964 an den separaten Ego-Armen. Der Haaransatz, die Stirnlocken, die Kieferkontur, Augenpartie, Nasenflügel, das Ohrmodul und die Brustverschlüsse wurden am 3D-Modell bearbeitet. Der Körper hat zwei Materialplätze. HeroSurface enthält die Ausrüstung und Haare. VexFace nutzt eine separat generierte Frontaltextur mit angepassten UV-Koordinaten. Augen und Mimik sind statisch. Die neuen 2K-Materialien für Körper und Arme enthalten Keramik, Gewebe, Metall und Lichtzellen.

Die 24 Körperclips und 31 Egoclips verwenden die bisherigen Skelette. Für einen Spieltest das aktuelle Projekt in einen neuen Ordner entpacken, damit keine alten importierten Unreal-Assets verwendet werden. Mit J die Heldenansicht öffnen, H für VEX, G für die andere Teamfarbe. Danach in Core Break Nahansicht, Bewegung, Hände und Lesbarkeit auf Distanz kontrollieren.

## Werkzeuge ab Tide

- Für einen neuen Export wird das historische SK_Vex_Body.fbx aus Git-Commit 1984ec7 oder dem ursprünglichen Crew11-Paket gebraucht. Dann `blender -b --python-exit-code 1 -P Tools/VexArt/Sculpt.py -- /Pfad/zum/Original/SK_Vex_Body.fbx` ausführen. Die Formgebung arbeitet mit der ursprünglichen Reihenfolge der Punkte.
- `bash Tools/VexArt/regenerate.sh` baut mit C++17 und ImageMagick die Materialflächen und Teammaske erneut auf.
- `blender -b --python-exit-code 1 -P QA/VexCheck.py` prüft Materialplätze, Geometrie, Gewichte und sieben Posen. Mit `-- /Ordner/mit/beiden/Original-FBX` zusätzlich die Ruhepose vergleichen.
- `SAVE=1 SIZE=928 SAMPLES=100 OUT="$PWD/Preview/Vex_Studio.png" blender -b --python-exit-code 1 -P Tools/VexArt/Studio.py` erstellt die gepackte Szene mit Aufnahme. ORANGE=1 aktiviert die Gegnerfarbe, WIDE=1 die Ansicht für das Menü.
