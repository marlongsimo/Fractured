# Archiv der ursprünglichen Lieferung für UE 5.6

Für den aktuellen Stand gilt die [Anleitung zu Fractured 0.13.0](../../README.md).

# ORION-12 • UE 5.6 • Crew 1.1

Alle fünf Crew11-ZIPs in einen neuen Ordner entpacken. Dieses Update danach darüber entpacken und die gleichnamigen Dateien ersetzen. Es enthält auch die SURGE-5. Ein bestehender unveränderter Crew-Stand mit SURGE-5 funktioniert ebenfalls. Eigene Änderungen vorher sichern. Keine ältere Erweiterung danach einspielen. Bei geschlossenem Editor Tide/Start_Tide.cmd erneut ausführen. Die Importprüfung erwartet 175 Animationen.

- Taste 8 für ORION-12, 7 für SURGE-5. Linksklick löst genau einen Schuss aus. Halten wiederholt ihn nicht. 0,28 Sekunden Mindestabstand, frühere Klicks werden verworfen. Rechtsklick halten verengt das horizontale Sichtfeld von 94 auf 46 Grad. Der bestehende HUD-Zielpunkt liegt in der Visiermitte.
- R wechselt das gesamte Magazin. Bei 0 oder 7 verbliebenen Patronen sind danach jeweils 12 verfügbar. Die Reserve ist wie bei der Rift unbegrenzt. Bei leerem Magazin ist R nötig. Volle Magazine lösen keinen Wechsel aus. Dauer 2,2 Sekunden, unter Momentum 1,54 Sekunden. Der Einrastton kommt bei Frame 50, die Spielmunition wird am Clipende bei Frame 66 aktualisiert.
- Testwerte je Treffer sind 54 Punkte gegen Spieler und 38 gegen Strukturen. Die Trefferprüfung nutzt den bestehenden Strahl der Karte einschließlich Durchschlag durch eine erste geeignete Schicht.
- Preview/Orion12.blend und HeroArt/Gear/SM_Orion*.fbx enthalten das Modell mit separatem Magazin. Die Texturen sind eine 256er Materialpalette. Je Held wurden Grip, Aim, Fire, ScopedFire und Reload mit dem Suffix _Orion ergänzt. Visier und Magazin sind in Blender kontrolliert. Für Fähigkeiten und Außenansicht werden vorhandene Körper- bzw. Vesper72-Gesten genutzt. Der Magazinwechsel in der Außenansicht ist vereinfacht.
- QA/OrionTest.cpp testet die separaten C++-Regeln. Für die Abnahme im UE-Editor Taste 8 drücken, den Abzug halten und einen Rückgang von 12 auf 11 prüfen. Rechtsklick halten, zweimal im Abstand von 0,4 s klicken. R drücken und während des Wechsels schießen versuchen. Danach 12 einzelne Schüsse testen, leeres Magazin mit R wechseln und mit 7 die Pumpgun kontrollieren. Auf einem zweiten Client Magazinbewegung und Schadenswerte prüfen.

Die Unreal-Kompilierung, der Import und der Netztest sind hier noch offen. Die Bilder sind Blender-Renderings.
