# Fractured UE 0.1.0 · Neo Harbor

Separater C++-Prototyp für Unreal Engine 5.5 auf Apple Silicon. Der erste Vergleich konzentriert sich auf ein Duell gegen eine orange gepanzerte VEX. Unity 0.12.0 bleibt das Hauptspiel. Beide Projekte lesen dieselben Ausgangsmodelle.

**Prüfstand** · Die Spieldaten sind in Blender 4.3.2 erzeugt und geprüft. Die eigenständigen C++-Regeln und der simulierte Mac-Ablauf sind getestet. Der erste Build mit UnrealBuildTool, der Start unter Metal und die Messung auf dem MacBook stehen aus.

[Mac-Buildpaket mit Spieldaten](https://raw.githubusercontent.com/marlongsimo/Fractured/main/Media/Fractured-UE-0.1.0-Mac-Build.zip) · [Mac-Anleitung und Starttest](Mac/README.md)

## Eingabe und Spielablauf

| Eingabe | Aktion |
|---|---|
| Maus und WASD | Blick und Bewegung relativ zur horizontalen Blickrichtung |
| Umschalt links, Strg links oder C, Leertaste | Sprinten, ducken, springen |
| Rechte Maustaste halten | In 0,24 s anvisieren, gleiche Geschwindigkeit wie geduckt |
| Linke Maustaste, B | Feuern, zwischen Automatik und Dreiersalve wechseln |
| R | Magazin seitlich wegwerfen und Ersatz vom Gürtel holen |

Vesper72 mit 24 + 72 Patronen und 600 Schuss pro Minute. Bewegung, Sprung und Dauerfeuer erhöhen die Streuung. Beim ruhigen Anvisieren ist sie am niedrigsten. Der Gegner hat 13 bewegliche Trefferkapseln mit fünf Schadenszonen. Die Vesper verursacht bis 30 m am Oberkörper 23 und am Kopf 40 Schaden. Bei 60 m bleiben am Oberkörper 17.

Beide starten mit 200 Lebenspunkten und 50 Schildpunkten. Ein aktiver Schild halbiert die maximale Trefferverlangsamung von 28 auf 14 Prozent. Nach drei Sekunden erfolgt der Wiedereinstieg. Die KI sucht Sichtkontakt, weicht seitlich aus, schießt Salven und lädt nach. Das HUD zeigt Munition, Schild, Gesundheit, Feuerart und Treffer an.

## Umsetzung und Grenzen

- Der Spielmodus baut beim Start auf der Engine-Karte Entry die 492 Platzierungen aus Neo Harbor auf. 473 Objekte bilden die kollidierbare Welt, 19 den Hintergrund. Im leeren Editor-Viewport erscheint das Level erst beim Spielen.
- Die eigene Mesh-Komponente interpoliert vorberechnete Posen. Die Farben stammen aus Texturen und werden pro Vertex gespeichert. Die Materialwirkung, Lichtstimmung und CPU-Kosten sind für diesen Vergleich vorläufig. Das ausgeworfene Magazin verschwindet außerhalb des Sichtfelds.
- Der Server entscheidet über Schussfolge, Treffer und KI. Replikation von Bewegung, Werten und Aktionen ist vorbereitet. Es fehlen insbesondere die Außenansicht anderer menschlicher Spieler, Sitzungsverwaltung, Latenzausgleich und Netzwerktests.
- 3v3 Core Break, Kaufmenü, Heldenwahl und die vollständige Team-KI gehören weiterhin zur Unity-Fassung. Für dieses Duell sind keine neuen Modelle nötig.

## Daten und Tests

Aus dem Stammordner des vollständigen Repositorys mit Blender 4.3.2, Python 3.9+ und einem C++17-Compiler ausführen.

```bash
bash Unreal/Tools/prepare.sh
bash Unreal/Tests/check.sh
python3 Unreal/Tools/bundle.py ../Fractured-UE-0.1.0-Mac-Build.zip
```

Der letzte Schritt erstellt das Quellpaket mit vorberechneten Daten. Es benötigt beim Empfänger kein Blender. Im vollständigen Repository werden die Daten beim Mac-Build neu erzeugt. Die FBX-Dateien bleiben unverändert.

Beim ersten Spieltest auf einem Mac zuerst Mausachsen, Boden, Kollision, Visier und Magazinbewegung prüfen. Anschließend Kopf, Rumpf und Beine treffen, Schildbruch und Wiedereinstieg beobachten. Für den Vergleich mit Unity bei gleicher Auflösung nach 20 Minuten die Bildzeit mit `stat unit` und die Bildrate mit `stat fps` erfassen.
