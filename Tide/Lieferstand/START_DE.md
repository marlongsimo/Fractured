# Archiv der ursprünglichen Lieferung für UE 5.6

Für den aktuellen Stand gilt die [Anleitung zu Fractured 0.13.0](../../README.md).

# FRACTURED · Neo Harbor / Tide
Update ORION-12 einschließlich SURGE-5. Siehe ORION12_DE.md für Taste 8 und Steuerung.
C++-Quellprojekt für Unreal Engine 5.6. Ziel ist eine begehbare 5v5-Karte mit lokalem Bruch, fünf Anlagen und Echo. Keine fertigen Engine-Binärdateien. Der erste Build erzeugt die Unreal-Assets und das Level auf deinem Rechner. Die Ansichten in Preview sind Blender-Renderings.

## Windows-Schnellstart

1. Alle fünf ZIPs zusammen in einen NEUEN Ordner entpacken. Es muss genau einen gemeinsamen Tide-Ordner geben. Die vorherige Neo-Harbor-Lieferung ist bereits enthalten. Wähle einen kurzen, beschreibbaren Pfad, etwa D:\Spiele\Tide. UE 5.6 und die C++-Werkzeuge für Unreal einschließlich Windows SDK müssen installiert sein. Eine offene Tide-Editorinstanz vorher schließen.
2. Start_Tide.cmd doppelklicken. Bei abweichendem Installationspfad in der Eingabeaufforderung z. B. `Start_Tide.cmd "D:\Epic\UE_5.6"` verwenden. Das Skript ruft den Unreal-Build auf, startet den Editor für den Import und öffnet anschließend die erzeugte Karte. Der erste Shader-Build kann dauern.
3. Im Editor **Play → Selected Viewport** wählen und in den Viewport klicken. Für spätere Starts die Karte **/Game/Tide/Maps/NeoHarbor** öffnen. Das Projekt verwendet zunächst Entry als leere Startkarte. Im Spiel erzeugt der GameMode die Arena auch auf dieser Karte. Für Packaging NeoHarbor nach erfolgreichem Import als Game Default Map wählen und zur Cook-Liste hinzufügen.
4. Zum schnellen Einstieg vom Angreiferstart nach links laufen, dann Richtung A. Die gelbe Einsatzwand Panel751 liegt bei X −500, Y −2400 in Zentimetern. Das Fadenkreuz auf einer Stelle halten. Mit der Rift entsteht beim vierten direkten Treffer eine Öffnung. Zum Vergrößern die Ränder treffen.

## Helden 1.1

4 / 5 / 6 wählen im eigenen Startbereich Vex, Lyra und Pulse. Alternativ F1–F3, falls der Editor sie freigibt. 1 / 2 / 3 wechseln Spark, Rift und Vesper72. Linksklick schießt, Rechtsklick zielt, R lädt nach. Bei einer laufenden Aktion den Wechsel anschließend erneut drücken. Im Einzeltest erzeugt K Eigenschaden. P und O spielen Plant und Defuse als Vorschau ab. Die Außenansicht kontrollierst du über ein zweites PIE-Fenster.

| Figur | Q | F | Passiv |
|---|---|---|---|
| Vex | Dash 5 m in Blickrichtung auf der Horizontalen, 0,17 s, 5 s Abklingzeit | Selbstheilung +35 nach 19 Frames, 10 s Abklingzeit | Momentum verkürzt nach Abschuss 5 s lang die Nachladezeit um 30 % |
| Lyra | Drohne zum verletzten Verbündeten im Zielkegel bis 15 m, sonst zu Lyra. +35, 6 s Abklingzeit | Nach 10 Frames +25 temporärer Schild für 3 s im sichtbaren 5-m-Umkreis, 8 s Abklingzeit | Eigener Schild regeneriert nach 2 statt 4 s |
| Pulse | Zerstörbarer Bewegungssensor für 12 s, 6 m, 8 s Abklingzeit | Sonde bis 25 m, Momentaufnahme im 4-m-Umkreis, 5 s Abklingzeit | Meldung nach 1 s gegnerischer Schalterbedienung, auch bei späterem Abbruch |

Testbalance mit 100 Leben und 25 regenerierenden Schildpunkten. Bonusschild wird zuerst verbraucht und ist nicht stapelbar. Kein Teamschaden. Wiederkehr nach 3 s. Ein fehlgeschlagener Platzierungsversuch verbraucht die Abklingzeit. Orange Markierungen sind kurze Positionsmeldungen ans Team. Die Sichtprüfung verwendet die Kollisionsgeometrie der Karte. N startet die Planungsphase und entfernt aktive Geräte.

### Aufbau und Grenzen

- Source/Tide/Crew.cpp und CrewRules.h enthalten die konkrete Spiellogik. Der Server steuert Treffer, Geräte, Regeneration und Freigabezeitpunkte. Die Effektwerte sind Testwerte. Der Dash nutzt einen Kapsel-Sweep ohne eigene Client-Vorhersage.
- Tools/HeroImport.py erzeugt unter /Game/Tide/Crew sechs Skeletal Meshes, Animationssequenzen, zehn statische Modelle und Materialien. HeroArt enthält die bearbeitbaren FBX-Exporte und Texturen. Spark und Rift teilen einen identischen Atlas. 2K für Körper, Arme und Waffen, 1K für Geräte, 512 für die Sonde. VexFP-Texturen liegen aus Platzgründen im ersten Archiv.
- Clips.csv ist die vollständige Liste pro Held mit Start bei Frame 0 und 30 fps. EventFrames.csv enthält ergänzende Daten der Bewegungsbibliothek. Die C++-Zeitsteuerung setzt die Fähigkeiten um. Fußkontakte sind Referenzwerte. Es werden keine AnimNotifies generiert.
- Der Test-Pawn spielt einzelne Sequenzen direkt ab. Die drei additiven Körpergriffe pro Figur sind für eine spätere Überlagerung im AnimBP importiert. Bei Lyra und Pulse bleiben frühere Body01-Versionen zusätzlich verfügbar. Die Außenansicht verwendet die rechte Hand und feste Waffenabstände. Zweihand-IK, weiche Übergänge, präziser Magazintausch aus der Außenansicht und finale Partikeleffekte fehlen. Die Ego-Arme verwenden eigene animierte Anker für Waffe und Magazin. Clipping, Zielbild und Bewegungen im Netz müssen im Editor abgestimmt werden.
- Nach dem Import in der Session Frontend Automation nach Tide.Crew.Skeletons suchen. Der Test prüft Größe, Hand, Anker und eine Referenzanimation pro Rig. Für die Funktionsprüfung Vex per K verletzen und F auslösen, mit Q gegen eine intakte Wand laufen, Lyra mit einem dritten Spieler im gleichen Team testen und Pulse vor und nach einem Durchbruch prüfen. Für den Sensor muss der Gegner in Bewegung sein.
- Ohne UE lassen sich in der Projektwurzel mit Python 3 die Skripte Tools/CheckParts.py (unveränderte Lieferung), QA/CrewCheck.py und QA/validate.py ausführen. QA/Roundtrip.log stammt aus Blender. QA/CrewTest.cpp enthält den unabhängigen C++20-Regeltest. Die UE-Tests sind noch auszuführen.

## Manueller Weg und Fehlerdiagnose

- Projektdateien für Tide.uproject erzeugen und das Target TideEditor als Development Editor bauen. Auf einem Mac das Editor-Target mit der für deine UE-Version eingerichteten Xcode-Toolchain bauen. Das Windows-Skript ist nur ein Komfortweg.
- Projekt öffnen. Falls der automatische Import ausbleibt, im Editor **Tools → Execute Python Script** für Tools/BuildHarbor.py verwenden. PythonScriptPlugin und EditorScriptingUtilities sind für den Editor eingetragen. Das Skript wechselt das Level. Vorher ungesicherte Arbeit speichern. Es schreibt unter /Game/Tide und überspringt vorhandene Assets gleichen Namens. Für einen sauberen zweiten Import eine frische Projektkopie verwenden.
- Ergebnis ist Content/Tide/Maps/NeoHarbor.umap mit einem TideArena-Actor. Der Actor erzeugt Geometrie, Kollisionen und Licht aus der Layout-Tabelle. Wenn die Ansicht nach erneutem Laden leer ist, den Actor im Outliner auswählen und **Rebuild Harbor** im Details-Panel auslösen. Im Play Mode wird die Arena ohnehin aufgebaut. Den Actor am Ursprung ohne Skalierung oder Rotation belassen. Keine zweite Kopie platzieren.
- Bei Problemen die erste Fehlermeldung im Buildfenster und Saved/Logs/Tide.log prüfen. Saved/TideReady.txt wird erst nach dem Import erzeugt. Ohne Quellimport gibt es eine vereinfachte Darstellung mit Engine-Würfeln. Fehlende Modelle oder Materialparameter im Importlog prüfen.
- Der Content-Ordner ist bei Auslieferung leer. Die 33 FBX-Module, fünf 2K-Karten und neun Mono-WAVs liegen in SourceArt. Die Figuren und Ausrüstungsmodelle liegen unter HeroArt.

## Bedienung

| Taste | Funktion |
|---|---|
| WASD, Maus | Laufen, Blickrichtung |
| Umschalt, Strg links, Leertaste | Sprinten, ducken, springen |
| 1, 2, 3 und linke Maustaste | Strukturschüsse mit Spark-, Rift- und Vesper72-Profil |
| E | Schalter aus maximal 3,30 m anvisieren und zwei Sekunden halten |
| Tab | Im Einzeltest gegenüberliegenden Start wählen |
| N | Host beginnt die nächste Planung und setzt Figuren auf ihre Starts |
| H | Host setzt die Bausubstanz und Anlagen auf Halbzeitstand zurück |
| Links / rechts und V | Reparatur oder Verstärkung auswählen und abstimmen |
| Eingabetaste | Host rechnet ab und startet die nächste Testrunde |

Bei einem Test ohne Mitspieler gilt V für einen Platz auf der jeweils zuständigen Seite. Neue Stimmen ersetzen die alte Wahl desselben Platzes. Mit N und direkt danach Enter bleiben zulässige Durchbrüche erhalten. Bei der nächsten Planung für Panel751 stimmen, dann Enter. Die reparierte Wand kostet 35 Punkte. Mit H und Enter auf den Anfangszustand zurücksetzen. Teams werden dabei nicht automatisch neu zugeteilt.

## Spielbare Geometrie

72 × 100 m, zehn Starts, zwei unzerstörbare Kernflächen mit je 3,50 m Radius. UE-Koordinaten in Zentimetern. +X zeigt von den Angreifern zu den Verteidigern, +Y von A nach B, +Z nach oben. Der A-Ring liegt bei (1400, −2400), der B-Ring bei (1400, 2400). Außenwege auf +2 m, Transit auf +4 m, acht Rampen und Querwege. Auf dem Plan bezeichnet Mid die Unterführung.

| Menge | Angreifbar | Wirkung |
|---:|---|---|
| 13 | Keramikwände | Je 16 × 16 Felder, 25 cm Raster. Lokaler Durchbruch mit Rechteckkollisionen |
| 33 | Niedrige Deckungen | Schutz fällt weg |
| 14 | Kisten | Leichte Deckung mit Durchschuss |
| 11 | Glasfelder | Sieben vertikale Scheiben und vier Glasböden brechen nach einem Treffer |
| 12 | Geländer | Höhensprünge oder neue Winkel. Die äußere Kartengrenze bleibt fest |
| 4 | Frachtcontainer | Nach 260 Strukturpunkten vollständig entfernt |
| 3 | Türen | Öffnen nach 135 Strukturpunkten |
| 12 | Leuchten | Leuchtkörper fällt für 20 Sekunden aus. Die Grundbeleuchtung bleibt |
| 6 | Kühlleitungen | Kurzer Dampfstoß, Rückkehr nach 6 Sekunden |
| 3 | Sicherungen | Kran, Schleuse oder Brücke für 12 Sekunden blockiert |

Nur Keramik bricht feldweise. Bei allen anderen Typen verschwindet das jeweilige Modul als Ganzes. Für wiederkehrende Bauteile verzögert eine belegte Fläche den Wiederaufbau. Lokale Splitter haben keine Kollision. Stahlrahmen, Startschutz, bewegliche Antriebe und die übrigen Gebäude bleiben erhalten.

Die drei Waffenprofile verursachen 14, 25 oder 44 Punkte Strukturschaden. Ein Strahl kann eine intakte Schicht durchdringen. Durch Glas bleiben 84 %, durch Kisten 54 % und bei Vesper72 durch Tür oder Keramik 33 %. Figuren erhalten abhängig vom Waffenprofil 24, 17 oder 36 Schaden vor Durchschlagsverlusten. Das Magazin fasst 12, 32 oder 24 Schuss. Reserve unbegrenzt.

## Infrastruktur und Echo

Kran bei A verschiebt einen Container um 7 m. Das Hubtor bei B steigt um 3 m. Der Transitsteg hebt sich um 5 m und lässt die untere Route offen. West und East fahren niedrige Deckungen aus dem Boden. Acht Schalter steuern diese fünf Anlagen. Nach 2 s Bedienung folgen 2 s Warnung, 2,5 s Fahrt und 15 s Sperre. Belegte Volumina und defekte Sicherungen halten die Fahrt an. Für einen späteren Kern-Actor das Actor-Tag TideCore und eine abfragbare Kollisionsform verwenden. Die letzte abgeschlossene Position bleibt über Runden erhalten.

Die ersten drei dauerhaften Brüche je A- und B-Bereich werden in Serverreihenfolge übernommen. Mid, Leitungen, Sicherungen und Lampen setzen zurück. Die Planung stellt 100 Punkte je Seite bereit. Südliche Bauteile gehören zum Angriff und nördliche zur Verteidigung. Stimmenzahl und danach die stabile ID entscheiden. Kosten sind 10 für Glas, 15 für Kisten, Geländer und Deckungen, 20 für Türen, 30 für Container, 35 für eine Wand und 45 für die einründige Verstärkung einer intakten Keramikwand. Echo gilt nur innerhalb der laufenden Sitzung.

## Multiplayer und Integration

Für den ersten Netztest zwei PIE-Spieler mit **Play As Listen Server** starten, dann bis zu zehn testen. Die Plätze wechseln zwischen beiden Seiten. Andere Spieler erscheinen im gewählten Ganzkörpermodell. Ein Client schießt, der andere prüft die Öffnung auch von der Gegenseite. N, H und Enter liegen beim lokalen Host. Bei Dedicated Server die Blueprint-Aufrufe BeginPlanning und FinishPlanning über den autoritativen Rundenmanager auslösen.

TideMode teilt Plätze zu. TideWalker sendet Eingaben. TideArena prüft Schussrichtung, Profil, zeitlichen Abstand, Schalterdistanz und Belegung auf dem Server. Der replizierte Zustand enthält Wandfelder, Anlagen, Stimmen und Budget. Er ist für Karten- und Replikationstests gedacht. Bandbreite, Latenz, Bewegungskorrektur, Join-in-Progress und zehn echte Clients sind noch nicht getestet. Es gibt keine Lag Compensation, keine persistente Datenbank und keinen Matchmaking-Dienst.

Für das Hauptspiel IsSite, FireProfile, StructuralHit, BeginPlanning und FinishPlanning verwenden. Die Testfigur muss bei einem Austausch mit den Server-RPCs und der Platzvergabe verbunden werden. Vollständige Kernregeln mit Siegbedingungen und Bots sind weiterhin offen.

## Reproduzierbare Prüfungen

- Source/Tide/TideCore.h wird von Spiel und QA/RulesTest.cpp gemeinsam benutzt. Der C++20-Test wurde mit g++ und UndefinedBehaviorSanitizer ausgeführt. Er prüft u. a. Öffnungen, Reparatur, Echo, Sperrzeiten, Belegung und die Kollisionsrechtecke bei 5.000 Rasterzuständen. QA/core.log enthält die Ausgabe.
- QA/routes.py prüft mit NumPy und SciPy alle 10 Startplätze gegen A, B und Mid in 32 Konfigurationen. Das sind 960 Erreichbarkeitsprüfungen. Der Bodenrastertest berücksichtigt maximal 36 cm seitlichen Sicherheitsabstand und vermeidet erhöhte Routen. Er prüft beide Endstellungen von Kran, Tor, West und East sowie alle Bruchteile geschlossen oder entfernt. Die Brücke liegt oberhalb der Prüfhöhe. Dies ist kein Ersatz für Unreal-Kapselsweeps oder Balance-Tests.
- Tools/Base.json ist das ursprüngliche Layout. Tools/layout.py erzeugt die erweiterte Tabelle Tools/Tide.json, Source/Tide/TideLayout.inl und die Testtöne. Nach einer Layoutänderung neu kompilieren. Preview/Tide.html ist ein lokaler Taktikplan. Er simuliert keine Treffer oder neuen Laufwegberechnungen.
- Im Editor steht nach dem Build der zusätzliche Automation-Test Tide.Echo.WallRepair bereit. Auf dieser Erstellungsumgebung war kein Unreal Editor vorhanden. UBT, Unreal Header Tool, Python-Import im Editor, Play Mode, Cook und Netzwerkbetrieb wurden nicht ausgeführt. Die Renderings stammen aus Blender.
