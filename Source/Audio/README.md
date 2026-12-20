# Neo Harbor – Audio 0.12.0

Alle 14 neuen Mono-Samples sind synthetisch und verwenden keine Fremdaufnahmen. Jedes Geräusch hat zwei abwechselnde Varianten. Die Tonhöhe variiert zusätzlich im Spiel, unabhängig vom Zufallsgenerator für Treffer.

Die Hörprobe [NeoHarbor.wav](NeoHarbor.wav) enthält ab Sekunde 0 je zwei Schritte auf Keramik, markiertem Laufweg, Metallrost und Energieplatte. Ab Sekunde 4 folgen Spark, Rift und Vesper72 mit der Feuerrate aus den Waffenprofilen. Ab Sekunde 8,6 spielen leisere Schüsse von links und rechts. Die Hörprobe ist offline gemischt. Räumliche Dämpfung und Positionierung im Unity-Player separat prüfen.

Im Projektverzeichnis mit Python 3 reproduzieren

```sh
python3 Source/Audio/synthesize.py
python3 Source/Audio/preview.py
```

Der zweite Aufruf prüft Format, Pegel, unterschiedliche Varianten und die Stille an beiden Clipgrenzen. Die Hörprobe liegt außerhalb des Ressourcenordners.

## Test im Spiel

- Die markierten Wege zwischen den Zielpunkten und den Startbereichen verwenden Floor_2. Seitlich über Floor_1, Floor_3 und Floor_4 gehen. Auf Treppen den Metallklang prüfen. Mit Ducken und Sprinten Lautstärke vergleichen.
- Die Bots aus mehreren Blickrichtungen hören und die drei Waffen unterscheiden. Dauerfeuer bei vollem Team prüfen. Der Pool umfasst 24 Stimmen. Eigene Schüsse und Kernwarnungen haben Vorrang vor leisen Schritten und Einschlägen.
- Beim Nachladen ins Hauptmenü wechseln. Das Geräusch soll dort enden. Lautstärke auf null stellen und anschließend wiederherstellen.
