# FRACTURE 0.2 · Art-Briefing
Erde 2080, Trainingsdeck über einer Küstenstadt. Große, kantige Farbflächen mit leicht abgerundeten Kanten. Helle Keramik, dunkelblaues Metall (#172E47), Cyan für den Spieler, Koralle für Gegner, Gelb für Schwachstellen. Wenig Kratzer. Silhouetten müssen auf 14 m lesbar bleiben. Eigene Entwürfe ohne fremde Logos.

## 1 · Abfangdrohne (Drone_01.fbx)
Kompakter schwebender Sicherheitsroboter mit zwei kurzen seitlichen Schubdüsen. Ursprung auf dem Boden unter der Mitte. Maße in Metern, Reihenfolge Breite × Höhe × Tiefe.
- Body 0,90 × 1,30 × 0,60, Mittelpunkt Y 1,00. Korallenrote Frontplatte mit dunklem zentralem Laseremitter auf Y 1,40.
- Head 0,55 × 0,55 × 0,55, Mittelpunkt Y 1,95. Gelbes Sensorgehäuse mit schwarzem Visier. Separates Objekt für Trefferfeedback.
- Düsen rein dekorativ. Gesamtbreite maximal 1,20. Keine Fluganimation erforderlich. Zielbudget 8.000 Dreiecke und ein 1024er Textursatz.

## 2 · Impulsgewehr (Rifle_01.fbx)
Rechtshändige Ego-Perspektive. Kompakter 72 cm langer Karabiner mit dunkelblauem Gehäuse, weißer Außenplatte und cyanfarbener Ladestandanzeige oben. Besonders die Rückseite und Oberseite detaillieren. Flaches Visier, damit die Mitte des Bildes frei bleibt.
- Ursprung am Abzug. Magazin vor dem Griff und Verschluss separat beweglich. Leere Objekte Muzzle an der Laufspitze sowie Grip_L und Grip_R an den Handpositionen.
- Zielbudget 20.000 Dreiecke, 2048er Texturen. Später passende geriggte Unterarme mit Handschuhen und Clips für Idle, Schuss (0,1 s), Nachladen (1,4 s) und Dash (0,16 s).

## 3 · Trainingsdeck (modulares Set)
Je ein Bodenfeld 2 × 0,15 × 2 m, Wand 4 × 4 × 1 m, Deckungsblock 2 × 2 × 1 m und Frachtkiste 3 × 2 × 3 m. Ursprung unten mittig, Bodenfeld oben mittig. Weiße Paneele, eingelassene dunkle Fugen, cyanfarbene Randstreifen. Gemeinsamer 2048er Texturatlas. Keine fest eingebauten Schatten.

## 4 · Ton und Symbole
Mono-WAV 48 kHz, 24 Bit, trocken ohne Musik. Drei kurze Gewehrschüsse, Magazinwechsel 1,4 s, heller Kopftreffer, dumpfer Körpertreffer, aufsteigender Warnsignalton 0,8 s, Laserimpuls, Dash und Heilton. Zwei transparente weiße PNGs 256 × 256 für Dash (Doppelpfeil) und Heilung (Plus im Ring).

## Übergabe
FBX, 1 Unity-Einheit = 1 m, nach Import +Y oben und +Z vorwärts, Skalierung 1. UVs und Normalen mitliefern. PNG für Base Color ohne Licht, optional Normal Map, Metallic und Smoothness. Built-in Render Pipeline, keine speziellen Shader nötig. Originaldateien und kommerzielle Nutzungslizenz aufbewahren. Vor dem Kauf reicht ein Link mit Lizenz und Modellvorschau. Für eigene Modelle zuerst eine Ansicht von vorn, seitlich und schräg liefern. Import und Anbindung an die bestehenden Collider erfolgen separat.
