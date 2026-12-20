# FRACTURE 0.7 · Art-Briefing
Erde 2080, Trainingsdeck über einer Küstenstadt. Große, kantige Farbflächen mit leicht abgerundeten Kanten. Helle Keramik, dunkelblaues Metall (#172E47), Cyan für den Spieler, Koralle für Gegner, Gelb für Schwachstellen. Wenig Kratzer. Silhouetten müssen auf 14 m lesbar bleiben. Eigene Entwürfe ohne fremde Logos.

## 1 · Relay (vorhanden)
Modell und Texturen unter Assets/Resources/Relay. SensorHead und Triebwerke verwenden die Multiplikatoren aus dem Waffenprofil. Der Emitter gehört zum Körper.

## 2 · Vesper72 (vorhanden)
Gewehr mit eingebautem Magazin. Animierte FP-Arme sind seit 0.9.7 eingebunden.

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

CompactWeaponView richtet Rift und Spark an den Visierankern aus. Die Rift verwendet das eingebaute Magazin. Der separate Magazinexport steht für spätere Effekte bereit. Den Sitz der Hände und das Sichtfenster im Unity-Editor prüfen.

CoreDeviceView spielt die durchgehende FBX-Zeitleiste mit 30 Bildern pro Sekunde nach dem Stand der Runde ab. Beim Abbruch läuft der bereits gezeigte Teil der Platzierung beschleunigt zurück. Bei fehlender Zeitleiste lädt das Spiel das statische Modell und meldet eine Warnung. Keine Clips von Hand aufteilen.

Test im Projektordner mit Mono

```sh
mcs -r:System.Numerics -out:/tmp/check95.exe Assets/HarborBrain.cs Assets/HitSlow.cs Assets/CoreBreak.cs Assets/CoreTimeline.cs Source/CheckCoreTimeline.cs Assets/HeroId.cs Assets/HeroCombat.cs Assets/LyraGuard.cs Assets/LyraHeal.cs Assets/ReconRules.cs Assets/WeaponProfile.cs Assets/WeaponState.cs
mono /tmp/check95.exe
```

## 0.9.6 · Benutzeroberfläche

Die Schriften Barlow SemiBold und Barlow Condensed Bold stammen aus dem Google-Fonts-Repository (SIL Open Font License, Source/Hud/OFL.txt). Source/Hud/RenderWeapons.py erzeugt die transparenten Kartenbilder aus den drei FBX-Modellen in Blender. Source/Hud/Icons.sh erzeugt die Symbole mit Inkscape. Alle Laufzeitdateien liegen unter Assets/Resources/Hud.

Source/Hud/CheckHud.cs prüft die Layoutgrenzen und exportiert HTML mit Beispieldaten. Der Test verwendet die Profile aus Source/CheckWeapons.py mit CheckHud.Run als Einstieg. Die HTML-Vorschau benötigt die HUD-Dateien, NeoHarbor.png und ein First-Person-Rendering als Pulse-Grip.png im gleichen Verzeichnis. Die Fragmente #shop, #game und #plant zeigen die drei Ansichten.

## 0.9.7 · VEX FP, Site Plate und Site Sign

Unter Assets/Resources liegen die Ordner Vex_FP, Site_Plate und Site_Sign. In den gleichnamigen Source-Ordnern befinden sich die Lizenztexte und ursprünglichen Installationshilfen. Die Editor-Skripte der Einzelpakete bleiben außerhalb von Assets. Für Play ist kein manuelles Aufteilen der FBX-Dateien nötig.

VexMotionImport importiert die vollständige Generic-Zeitleiste. VexArms liest die Posen mit 30 Bildern pro Sekunde nach den Grenzen in Source/Vex_FP/Clips.csv aus. Die Ziel- und Nachladezeiten folgen dem Waffenprofil. WeaponSocket führt die Waffe. MagazineTarget steuert den Versatz des eingebauten Magazins. Falls der Clip fehlt, lädt das Spiel die bisherigen Griffe und gibt eine Warnung aus.

Der Core nutzt die Magazin-Griffpose, den offenen Zeigefinger und eine berechnete Zweigelenkbewegung. Die lokale Ego-Kamera zeigt das Gerät vor den Händen. Bei Abbruch und Abschluss wechselt es wieder zur Weltansicht. Dies ist eine Lösung für den lokalen Einzelspieler. Die Blickrichtung ist während der Bedienung weiterhin frei. Fingerkontakt und Übergänge bei 16:9 und 16:10 im Unity-Editor prüfen.

Die zwei Bodenringe haben 1,65 m Radius. Vier A/B-Wegweiser hängen an den Deckungen im Süden und am Mittelcontainer im Norden. Die Dekoration verändert keine Kollisionen.

Für die drei Blender-Prüfbilder aus dem Projektordner mit Blender 4.3 ausführen.

```sh
blender -b Source/NeoHarbor/NeoHarbor.blend -P Source/Preview097/Rift.py
blender -b Source/NeoHarbor/NeoHarbor.blend -P Source/Preview097/Panel.py
```

## 0.9.8 · Lyra

Assets/Resources/LyraRig enthält den Körper in drei Detailstufen, beide FP-Modelle, den 2K-Atlas und die Teammaske. Die Vorschau verwendet die Mint-Variante des Materials. Die Maske steht für spätere Teamfarben bereit. Die 36 FP-Knochen und die Clipgrenzen stimmen mit VEX überein. Das Spiel verwendet Lyras eigene Bewegungsdatei mit dem gemeinsamen Zeitablauf. Die V-Vorschau zeigt das Körpermodell mit Schild und Drohne in der Ausgangspose. Laufanimationen für eine Third-Person-Spielfigur sind nicht enthalten.

Assets/Resources/LyraDrone enthält die offene und geschlossene Variante. Das Spiel schwenkt die Flügel am offenen Modell um 76 Grad und führt den Heilstrahl vom BeamOrigin aus. Das Gerät ist ein Begleiter ohne eigene Trefferpunkte. Die Wahl des Heilziels basiert auf der Sichtlinie des Spielers. Bei Hindernissen kann der visuelle Strahl ausgeblendet werden. Beim nächsten Unity-Test den Humanoid-Avatar, die LOD-Wechsel, die Schulterposition, den Heilstrahl in Deckung und das Nachladen aller Waffen prüfen.

Source/LyraRig und Source/LyraDrone enthalten Blender-Quellen, Lizenzen, zusätzliche Texturen und die ursprünglichen Editor-Helfer. Für Play genügt der automatische Import. Die Blender-Prüfbilder verwenden die Aktion Grip_Rift und die Ego-Zeitleiste. Sie zeigen keine laufende Unity-Szene. Die HUD-Ansichten verwenden Beispieldaten.

```sh
blender -b Source/NeoHarbor/NeoHarbor.blend -P Source/Preview098/Lyra.py
blender -b Source/NeoHarbor/NeoHarbor.blend -P Source/Preview098/Arms.py
```

## 0.9.9 · Pulse

Die drei Körpermodelle, beide FP-Modelle und Texturen liegen in Assets/Resources/PulseRig. Die Animation der Arme nutzt die gleichen Clipgrenzen wie bei VEX. Assets/Resources/PulseGear enthält Sensor, Faltanimation und Scanprojektil. PulseGearView bewegt die Gelenke zur Laufzeit. Den separaten Faltclip nicht gleichzeitig abspielen. Die Codebeispiele, Lizenzen und Zusatzdateien liegen unter Source/PulseRig und Source/PulseGear. Das Gear-Paket enthält die beiden Blender-Quellen für die Geräte. Die Körperansicht wurde aus dem gelieferten FBX für die Vorschau separat posiert.

Prüfbilder mit Blender 4.3 aus dem Projektordner erzeugen

```sh
FRAMES="$PWD/Media" blender -b Source/NeoHarbor/NeoHarbor.blend -P Source/Preview099/Pulse.py
blender -b Source/NeoHarbor/NeoHarbor.blend -P Source/Preview099/Arms.py
```

Im Unity-Editor die drei Helden nacheinander auswählen, Waffengriffe, LOD-Wechsel und Sichtfeld prüfen. In Core Break Lyras Impuls mit und ohne Kaufschild testen. Für Pulse die Sensorplatzierung an Wänden, den Projektilflug und die Zielmarkierung bei unterbrochener Sicht prüfen.

## 0.12.0 · Combat & Movement

Die [Neo-Harbor-Pakete](Source/NeoHarborHeroes/README.md) liefern die zusätzlichen Körperanimationen für Lyra und Pulse sowie VEX in drei Detailstufen. Der Shader TeamArmor liest die Maske bei VEX über den zweiten UV-Kanal, bei Lyra und Pulse über den ersten. HeroArmor teilt Skelett und Trefferkapseln zwischen allen Detailstufen. Bei einer relativen Bildschirmhöhe unter 44 % und 19 % wechselt das Modell, abhängig von der eingestellten Grafikqualität.

Für den Geometrievergleich aus dem Projektordner `blender -b --factory-startup --disable-autoexec --python-exit-code 1 -P Source/CheckArmor.py` ausführen. In Unity zuerst Tools → Fractured → Build Body Motion und anschließend Check Hero Combat ausführen. Beide laufen vor dem Mac-Export automatisch. Die 32 Zusatzclips liegen in den Controllern von Lyra und Pulse. JumpStart, AirLoop und Land sind für spätere KI-Sprünge vorbereitet. Die Vorschau mit V umfasst 24 Clips für VEX und jeweils 29 für Lyra und Pulse.

Das [VEX-Paket](Source/VexMotion02/README.md) liegt als Referenz unter Source. Der gemeinsame Importer liest die elf Zusatzclips in Assets/Fractured/VexMotion02 und ergänzt direkt Vex_Body. Die drei Griffposen nutzen AdditiveArms mit Frame 0 als Referenz. Das optionale separate Setup aus dem Paket wird nicht benötigt. Im KI-Gefecht steuert die Simulation die Strecke des Dash und die Heilwirkung bei Frame 19. Die Ego-Arme und die sofortige Q-Heilung für menschliche Spieler bleiben unverändert.

Der Blender-Test läuft über `blender -b --factory-startup --disable-autoexec --python-exit-code 1 -P Source/CheckVexMotion.py`.

[Die Audioquellen und die Hörprobe](Source/Audio/README.md) lassen sich mit Python erzeugen. Das Spiel verwendet bis zu 24 Audiokanäle, 64 kurzlebige Effekte und 20 Hülsen je Schütze.
