# Fractured 0.13.0 · Unreal Engine 5.9

[Unreal-Projekt für den Mac herunterladen](https://github.com/marlongsimo/Fractured/archive/refs/heads/unreal-5.9.zip) · [Start, Steuerung und Tests](Unreal59/README.md)

Aktive Entwicklung in **Unreal59** mit Neo Harbor, 3v3 Core Break, Training, Erkundung, drei Helden und fünf Waffen. Der Mac-Build ist vorbereitet. Der erste Unreal-Spieltest steht aus. Der ältere Ordner Unreal enthält den separaten Duell-Prototyp.

## Unity-Archiv 0.12.0 · Combat & Movement

Lokaler 3v3-Hero-Shooter auf Neo Harbor für Unity 6. Beide Teams bestehen aus VEX, Lyra und Pulse. Du steuerst einen Helden, die KI die übrigen fünf. Dein Team ist türkis, das gegnerische orange. Im Training bleiben die Relay-Drohnen. Wer zuerst sieben Runden gewinnt, gewinnt das Match. Nach sechs Runden tauschen beide Seiten die Rollen.

[Unity-Cloud-Build ohne lokale Installation](UNITY-CLOUD.md) · [Lokaler Mac-Build](MAC.md) · [Steuerung und Start](START.txt) · [Vorschau mit Ton](Media/CoreBreak-0.9.mp4) · [Waffenwerte und Tests](WAFFEN.md) · [Assets](ASSETS.md)

[Separater Unreal-Prototyp 0.1.0 und Mac-Build](Unreal/README.md) · Erster Unreal-Spieltest offen

## Neu in 0.12.0

![VEX, Lyra und Pulse in gegnerischer Rüstung, Blender-Prüfansicht](Media/Armor-0.12.0.png)

Blender-Prüfansicht der Teamfarben. Beleuchtung und Materialien können im Unity-Spiel abweichen.

- Gegner tragen orange Rüstung mit dunklen Gelenken. Das eigene Team bleibt türkis, auch nach dem Seitenwechsel. Drei Detailstufen teilen jeweils ein Skelett und einen Satz Trefferzonen.
- Lyra und Pulse erhalten 16 zusätzliche Clips pro Figur. Je nach Laufrichtung blendet das Spiel zwischen Vorwärts-, Rückwärts- und Seitwärtsschritten über. In Deckung gehen die beiden in die Hocke. Griffposen und Gesten für die Fähigkeiten ergänzen die bisherigen Aktionen.
- Die KI beschleunigt, bremst und sucht bei niedrigem Lebensstand Deckung. Ein Teammitglied kann einen Verwundeten, Nachladenden oder Spieler am Kern abschirmen. Pulse bleibt beim Setzen des Sensors 1,1 Sekunden stehen.
- Funken, Mündungsfeuer, Verschlussbewegung, Rückstoß und ausgeworfene Hülsen zeigen den Schuss an. Ein Bogen am Fadenkreuz zeigt die Richtung eingehender Treffer. Kopftreffer und gegnerischer Schildbruch erhalten eigene Meldungen.
- [Hörprobe](Source/Audio/NeoHarbor.wav) mit vier Bodenarten und drei Waffen. Die synthetische Stereomischung wurde außerhalb von Unity erstellt. Im Spiel werden Waffengeräusche der KI räumlich ausgegeben.
- VEX kombiniert 13 Basisclips mit elf Aktionen aus Motion 02. Beim KI-Helden wirkt die Selbstheilung nach 19 von 36 Frames. Der Dash dauert 0,17 Sekunden. Die KI bleibt am Boden, AirLoop ist in der Vorschau verfügbar. Retargeting, Materialdarstellung und Bildrate benötigen noch einen Unity-Spieltest auf dem Mac.

## Hero Combat aus 0.11.0

- H oder ein Klick wechselt deinen Helden während der Kaufphase. Die beiden Verbündeten übernehmen automatisch die freien Rollen. Im Gefecht siehst du ihre LP und ihren Schutz links oben.
- VEX flankiert und nutzt Dash. Lyra begleitet Verletzte, heilt und schützt. Pulse überwacht die Zielpunkte mit Sensoren. „Geortet“ warnt dich vor einer gegnerischen Markierung. Die KI simuliert den Scan sofort, dein Projektil hat Flugzeit.
- Leicht, Normal und Schwer verändern ab dem nächsten Match die Reaktion, Drehgeschwindigkeit und Präzision beider KI-Teams. Die Figuren kaufen mit eigenem Guthaben, laden nach und suchen Deckung.
- Die fünf Figuren tragen Waffen und Schilde. Deine Schüsse treffen bewegliche Zonen für Kopf, Brust, Bauch, Arme und Beine. KI-Schüsse nutzen eine vereinfachte Kopf- und Körperberechnung mit Sichtprüfung.
- Pro Held sind elf Ganzkörperzustände im Gefecht eingebunden. Sprung und Landung sind in der Vorschau verfügbar. Die KI bewegt sich auf einem ebenen Raster.

## Menü aus 0.10.0

Im Hauptmenü mit Links und Rechts einen Helden wählen, mit Hoch und Runter den Modus wechseln und mit Enter starten. Alternativ Held und Modus anklicken. Core Break, Training und Erkundung laufen lokal auf Neo Harbor. Esc öffnet die Pause. Auflösung, Vollbild, Grafikqualität, FPS-Limit, FPS-Anzeige, Gesamtlautstärke und Mausgeschwindigkeit werden beim Anwenden auf dem Gerät gespeichert.

![Layoutvorschau des Hauptmenüs, außerhalb von Unity gerendert](Media/Menu-0.10.0.png)

[Rift im Anschlag](Media/Rift-Grip.png) · [Nachladen](Media/Rift-Reload.png) · [Core bedienen](Media/Vex-Panel.png)

Blender-Prüfansichten für die Handposen ohne HUD und neue Schilder. Die Bedienfeldansicht verwendet den statischen Kern.

![Pulse mit Bewegungsmelder und Scanprojektil](Media/Pulse.png)

[Heldenwahl](Media/Pulse-Hud-shop.png) · [Pulse im Gefecht](Media/Pulse-Hud-game.png) · [Nachladen](Media/Pulse-Reload.png)

| Held | Q | E |
|---|---|---|
| VEX | Selbstheilung | Dash |
| Lyra | Heilungsdrohne | Schutzimpuls |
| Pulse | Bewegungsmelder | Scanprojektil |

![Lyra mit Heilungsdrohne](Media/Lyra.png)

[Lyra im Kaufmenü](Media/Lyra-Hud-shop.png) · [Heilziel im HUD](Media/Lyra-Hud-game.png) · [Lyra lädt nach](Media/Lyra-Reload.png)

[HUD im Gefecht](Media/Hud-game.png) · [Kern platzieren](Media/Hud-plant.png)

Die UI-Vorschauen zeigen den gemeinsamen Layoutcode mit Beispieldaten über Blender-Renderings. Die ältere Videovorschau zeigt noch Stand 0.9.

## Einstieg

Den entpackten Projektordner in Unity Hub hinzufügen, eine leere 3D-Szene im Built-in Renderer öffnen, **Tools → Fractured → Build Body Motion** ausführen und Play drücken. Der Mac-Build erzeugt die Controller automatisch. Im Game-Fenster klicken. Die Umgebung entsteht zur Laufzeit. Für die Eingabe unter Player Settings **Input Manager (Old)** oder **Both** verwenden.

- Im Kaufmenü VEX, Lyra oder Pulse anklicken oder mit H wechseln. V öffnet die [drehbare Vorschau mit 24 Clips für VEX und je 29 für Lyra und Pulse](Source/BodyMotion/README.md). Im Editor vorher Tools → Fractured → Build Body Motion ausführen. Q heilt bei Lyra vorrangig einen sichtbaren verletzten Verbündeten im Umkreis von 12 m. Sind beide unverletzt, außer Sicht oder zu weit entfernt, heilt sie sich bei Bedarf selbst.
- Waffe, Schild und Teamziel lassen sich direkt anklicken. Bereit startet die Runde. Esc pausiert und setzt fort.
- In der Kaufphase mit 1, 2 oder 3 die Waffe auswählen, mit 4, 5 oder 6 ohne, mit leichtem oder mit schwerem Schild spielen, als Angreifer mit A oder B das Teamziel festlegen und mit Enter starten.
- Mit B im Gefecht zwischen Automatik und Dreiersalve der Vesper72 wechseln. R füllt das Magazin aus der begrenzten Reserve auf.
- Im gelben Ring stehen bleiben und G zum Platzieren oder Entschärfen halten. Die Bots können beide Aufgaben übernehmen.
- Nach dem Tod mit Tab zwischen lebenden Verbündeten wechseln. F wechselt den Modus und verwirft den aktuellen Matchstand.

## Entwicklung

[Teamablauf und Zuständigkeiten](AGENTS.md) · Mit Python 3 und Mono prüft `bash Source/check.sh` die Gegner-KI, Core Break, Lyras Heilung und Schutzimpuls, Aufklärung, Schilde, Core-Animationstiming, Waffen und das HUD-Layout. [Befunde des ersten Teamlaufs](Source/Teamcheck-0.9.6.md)

Spark hat ein eigenes Modell mit beweglichem Magazin und Schlitten. Rift hat ein eigenes Modell mit beweglichem Verschluss und Magazin. Das Core Device folgt dem Fortschritt beim Platzieren und Entschärfen. Die Tests in `Source/CheckHeroes.cs` prüfen unter anderem Rollenwechsel, Käufe, Reaktionszeiten, Fähigkeiten und vollständige Matches.

Der Matchtest läuft ohne Unity mit Mono aus dem Projektordner.

```sh
bash Source/check.sh
```

Der Referenztest verwendet die ursprüngliche v0.9-Konfiguration ohne Bot-Schilde. Die Schildtests laufen separat in derselben Testsuite. Der Test prüft unter anderem die Seitenwechsel, Kaufregeln, den Zuschauermodus, beide Zielpunkte und Siegbedingungen. Er gibt anschließend die Simulationsdaten eines Beispiels mit vorgegebenen Bewegungen und Treffern aus. Die Referenz liegt in Source/Trace9-current.txt. Source/Trace9.txt bleibt für die alte Videovorschau erhalten. Ab Sekunde 5,2 behält der bereits aktive Bot den Entschärfungsvorgang. Jede Zeile enthält Zeit, Phase, Ziel, ausführende Figur, Fortschritt und pro Figur X, Z, Lebenspunkte und Ziel-ID.

## Vorschau reproduzieren

Die Vorschau verwendet die Simulationsdaten und Blender. Kamera, HUD, Ton und Schnitt wurden für das Video erstellt. Es handelt sich um eine Visualisierung, die vom Unity-Spiel abweichen kann.

Für Blender 4.3, Python mit Pillow und NumPy, DejaVu Sans und FFmpeg aus dem Projektordner ausführen.

```sh
export FRAMES="$(mktemp -d)"
blender -b --disable-autoexec Source/NeoHarbor/NeoHarbor.blend -P Source/Preview09/render.py
python3 Source/Preview09/compose.py
```

Die Tags v0.1 bis v0.8 enthalten die aus Projektarchiven übernommenen Entwicklungsstände. Ab v0.9 wird direkt im Repository entwickelt.
