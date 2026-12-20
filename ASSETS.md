# FRACTURE 0.7 · Art-Briefing
Erde 2080, Trainingsdeck über einer Küstenstadt. Große, kantige Farbflächen mit leicht abgerundeten Kanten. Helle Keramik, dunkelblaues Metall (#172E47), Cyan für den Spieler, Koralle für Gegner, Gelb für Schwachstellen. Wenig Kratzer. Silhouetten müssen auf 14 m lesbar bleiben. Eigene Entwürfe ohne fremde Logos.

## 1 · Relay (vorhanden)
Modell und Texturen unter Assets/Resources/Relay. SensorHead zählt doppelt. Der Körper und beide Triebwerke zählen einfach. Der Emitter gehört zum Körper.

## 2 · Vesper72 (vorhanden)
Gewehr mit eingebautem Magazin. VEX-Unterarme aus dem Ganzkörpermodell abgeleitet. Für feinere Bewegungen fehlen noch animierte Griffposen.

## 3 · Neo Harbor (vorhanden)
33 Module und Layout unter Assets/Resources/NeoHarbor. Blender-Datei in Source/NeoHarbor.

## 4 · Ton und Symbole
Elf synthetische WAV-Dateien liegen unter Assets/Resources/Audio. Folgende Angaben gelten für einen späteren Austausch.
Mono-WAV 48 kHz, 24 Bit, trocken ohne Musik. Drei kurze Gewehrschüsse, Magazinwechsel 1,4 s, heller Kopftreffer, dumpfer Körpertreffer, aufsteigender Warnsignalton 0,8 s, Laserimpuls, Dash und Heilton. Zwei transparente weiße PNGs 256 × 256 für Dash (Doppelpfeil) und Heilung (Plus im Ring).

## Übergabe
FBX, 1 Unity-Einheit = 1 m, nach Import +Y oben und +Z vorwärts, Skalierung 1. UVs und Normalen mitliefern. PNG für Base Color ohne Licht, optional Normal Map, Metallic und Smoothness. Built-in Render Pipeline, keine speziellen Shader nötig. Originaldateien und kommerzielle Nutzungslizenz aufbewahren. Vor dem Kauf reicht ein Link mit Lizenz und Modellvorschau. Für eigene Modelle zuerst eine Ansicht von vorn, seitlich und schräg liefern. Import und Anbindung an die bestehenden Collider erfolgen separat.

## 0.9.5 · Rift und Core Device

Die gelieferten FBX-Dateien und Texturen liegen in Assets/Resources/Rift und Assets/Resources/Core. Die jeweiligen Lizenztexte, Originalanleitungen, Vorschauen und Editor-Skripte liegen unter Source/Rift und Source/Core. Die Einzelpaket-Skripte bleiben außerhalb von Assets. Für Play genügt der automatische Import über EquipmentImport.

[Originalvorschau Rift](Source/Rift/Preview/ThreeQuarter.png) · [Originalvorschau Core Device](Source/Core/Preview/ThreeQuarter.png)

CompactWeaponView richtet Rift und Spark an den Visierankern aus. Die Rift verwendet das eingebaute Magazin und VEX’ feste Griffpose. Der separate Magazinexport steht für spätere Effekte bereit. Den Sitz der Hände und das Sichtfenster im Unity-Editor prüfen.

CoreDeviceView spielt die durchgehende FBX-Zeitleiste mit 30 Bildern pro Sekunde nach dem Stand der Runde ab. Beim Abbruch läuft der bereits gezeigte Teil der Platzierung beschleunigt zurück. Bei fehlender Zeitleiste lädt das Spiel das statische Modell und meldet eine Warnung. Keine Clips von Hand aufteilen.

Test im Projektordner mit Mono

```sh
mcs -r:System.Numerics -out:/tmp/check95.exe Assets/HarborBrain.cs Assets/HitSlow.cs Assets/CoreBreak.cs Assets/CoreTimeline.cs Source/CheckCoreTimeline.cs
mono /tmp/check95.exe
```

## 0.9.6 · Benutzeroberfläche

Die Schriften Barlow SemiBold und Barlow Condensed Bold stammen aus dem Google-Fonts-Repository (SIL Open Font License, Source/Hud/OFL.txt). Source/Hud/RenderWeapons.py erzeugt die transparenten Kartenbilder aus den drei FBX-Modellen in Blender. Source/Hud/Icons.sh erzeugt die Symbole mit Inkscape. Alle Laufzeitdateien liegen unter Assets/Resources/Hud.

Source/Hud/CheckHud.cs prüft die Layoutgrenzen und exportiert HTML mit Beispieldaten. Der Test verwendet die Profile aus Source/CheckWeapons.py mit CheckHud.Run als Einstieg. Die HTML-Vorschau benötigt die HUD-Dateien, NeoHarbor.png und ein First-Person-Rendering als Harbor96.png im gleichen Verzeichnis. Die Fragmente #shop, #game und #plant zeigen die drei Ansichten.
