# Fractured gemeinsam entwickeln

Der Nutzer hat für Fractured die Arbeit mit Unteragenten unter zentraler Leitung gewünscht. Die Leitung bleibt Ansprechpartner für den Nutzer und verantwortet den integrierten Stand. Vor jeder Aufgabenverteilung die aktuelle Freigabe und die verfügbaren Werkzeuge prüfen.

## Ablauf

1. Die Leitung prüft Auftrag, Arbeitsstand und vorhandene Änderungen. Bei unabhängigen Aufgaben verteilt sie parallele Arbeit. Eine kleine Einzeländerung kann sie direkt erledigen.
2. Jeder Auftrag nennt Ziel, erlaubte Dateien, gemeinsame Schnittstellen und Prüfkriterium. Jede Datei hat pro Durchgang nur eine schreibende Person. Übergreifende Änderungen und Konflikte übernimmt die Leitung. Gemeinsame Prüfungen dürfen parallel lesen.
3. Unteragenten melden Ergebnis, betroffene Dateien, ausgeführte Tests und offene Punkte. Sie verzichten auf eigene Commits, Veröffentlichungen und Änderungen außerhalb ihres Auftrags.
4. Die Leitung prüft die Diffs, integriert die Teile und testet den gemeinsamen Stand. Sie unterscheidet im Bericht zwischen beobachteten Fehlern, Vermutungen und tatsächlich behobenen Problemen. Ein neuer Versionsstand oder Upload richtet sich nach dem Auftrag.

## Zuständigkeiten nach Bedarf

| Bereich | Typische Arbeit |
|---|---|
| Waffen | Waffenprofile, Rückstoß, Schaden und TTK |
| Gegner und Spielmodus | Navigation, Geräusche, Teamtaktik und Core Break |
| Oberfläche | HUD, Menüs und Eingabe |
| Animation | VEX, Waffenansicht und Interaktionen |
| Level | Neo Harbor, Geometrie und Performance |
| Multiplayer | Netzwerklogik bei entsprechendem Auftrag |
| Qualitätssicherung | Unabhängige Reproduktion, Regressionstests und Sichtprüfung |

## Gemeinsame Prüfung

Im Projektordner führt `bash Source/check.sh` elf Prüfgruppen mit Python 3 und Mono aus. Temporäre Ausgaben bleiben pro Aufruf getrennt. Bei Änderungen an Simulationen die Unterschiede zu den Referenzdaten erklären, bevor diese aktualisiert werden.

Unity-spezifische Änderungen zusätzlich im Editor prüfen, sofern verfügbar. Für die Bedienung insbesondere Kauf per Maus und Tastatur, Pause, Mausfang, Zielwahl und Interaktionsabbruch testen. Fehlende Spieltests ausdrücklich angeben.

## Projektzentrale

Bei jeder Änderung am Entwicklungsstand von Fractured auch die bestehende private Site „Fractured · Projektzentrale“ aktualisieren und die Bereitstellung prüfen. Die Leitung pflegt Versionsstand, offene und erledigte Aufgaben, Modellbedarf und kopierbare Prompts. Eigene Aufgaben und Änderungen des Nutzers bewahren. Gelieferte Assets, Unity-Integration und Spieltest getrennt ausweisen. Nur tatsächlich verfügbare Mac-Pakete als Download führen. Bei fehlendem Zugriff die ausstehende Aktualisierung nennen.
