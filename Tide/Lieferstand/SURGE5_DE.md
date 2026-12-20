# Archiv der ursprünglichen Lieferung für UE 5.6

Für den aktuellen Stand gilt die [Anleitung zu Fractured 0.13.0](../../README.md).

# SURGE-5 • Erweiterung für Crew 1.1 • UE 5.6

1. Editor schließen und die ursprünglichen fünf Crew11-Archive in einen neuen Ordner entpacken. Eigene Projektänderungen separat halten.
2. Surge5_UE56_Update.zip darüber entpacken und die geänderten Dateien ersetzen. Es gibt genau ein Tide/Tide.uproject. Der Patch enthält nur neue und geänderte Dateien.
3. Tide/Start_Tide.cmd erneut ausführen, auch wenn die Karte früher schon importiert wurde. Der gemeinsame Import mit ORION-12 erwartet 175 Sequenzen. In Play mit Taste 7 ausrüsten. 4–6 bleiben Heldenwahl.

## Ablauf

- Linke Maustaste einmal pro Schuss. In den ersten 0,20 s erfolgt der Rückstoß. Es folgt ein vollständiger Pumpvorgang über 16 Frames. Währenddessen ist kein Schuss möglich. Ein vorzeitiger Klick wird verworfen.
- Fünf Patronen insgesamt, keine sechste Kammerpatrone. Nach dem letzten Schuss pumpt die Figur und startet dann automatisch das Nachladen. R füllt ein teilweise leeres Magazin auf. Während des Pumpens vorgemerktes Nachladen beginnt danach.
- Pro Patrone 0,60 s. Die Gutschrift erfolgt bei Frame 13 von 18. Eine bereits geladene Patrone kann per Linksklick sofort verschossen werden. Die dabei angefangene, noch nicht gutgeschriebene Patrone verfällt ohne Munitionsgewinn. Unbegrenzte Reserve wie im Crew-Test. Vex' aktives Momentum verkürzt manuell gestartete Ladezyklen um 30 %.
- Testwerte pro Schuss sind neun Strahlen mit jeweils 13 Spielerschaden oder 8 Strukturschaden, maximal 32 m. Rechtsklick verengt die Streuung. Die Werte benötigen Spieltests.

## Umfang und Prüfung

Preview/Surge5.blend enthält das eigene Modell. HeroArt/Gear liefert drei separate FBX-Objekte und eine kompakte Farbpalette mit vier 256er Texturkarten. Die fünf neuen FP-Clips je Held heißen Grip_Surge, Aim_Surge, Fire_Surge, Pump_Surge und Insert_Surge. MagazineTarget führt den Vorderschaft bzw. die Patrone. Die drei synthetischen Testgeräusche liegen in SourceArt.

Für Spezialfähigkeiten nutzt die Ego-Ansicht die vorhandenen Vesper72-Gesten. Die Außenansicht nutzt die bestehenden Fire-, Aim- und Reload-Posen mit separat animiertem Vorderschaft. Die einzelne Patrone sieht nur der Schütze. Eigene Ganzkörper-IK, Hülsenauswurf und finale Effekte sind nicht enthalten.

QA/SurgeTest.cpp prüft dieselbe Zustandslogik wie der Server. In Blender wurden die FBX-Dateien rückimportiert. Unreal Build, Play und Netzwerk sind noch offen. Im Editor insbesondere Griffposition, Patronenkontakt, Blick durch das Visier, Mehrspieler-Timing und Nachladen nach 2 bzw. 5 Schüssen prüfen.
