# Erster Teamlauf für Fractured 0.9.6

Die sechs Standardprüfungen mit `bash Source/check.sh` bestehen. Zwei zusätzliche Grenzfälle lassen sich mit `bash Source/check.sh --core-edges` reproduzieren. Dieser separate Lauf endet bei einem Fehler mit Status 1.

## Core Break · in Mono reproduziert

- Bot 2 platziert an A. Nach 1,9 Sekunden kommt Bot 1 hinzu. Nach weiteren 0,1 Sekunden übernimmt Bot 1 mit 0,1 Sekunden Fortschritt. Ohne Bot 1 ist der Kern bereits aktiv. Ein laufender Vorgang sollte beim bisherigen Bot bleiben, solange er berechtigt ist.
- Bei 3,99 Sekunden Entschärfungsfortschritt und 0,02 Sekunden Restzeit führen zwei Schritte von je 16,5 ms zur Entschärfung. Ein Schritt von 33 ms führt zur Detonation. Die frühere Aktion sollte in beiden Fällen gewinnen.

## Oberfläche · anhand des Codes gefunden, im Editor zu prüfen

- Im Training einen Punkt erzielen, Esc drücken und 1, 2, 3 oder T testen. Die Tasten werden vor der Pausenprüfung verarbeitet und können die Runde zurücksetzen.
- Bei 1800 CR erst 3 und 6, dann innerhalb einer Sekunde 5 drücken. Nach der gültigen Auswahl kann die vorherige Fehlermeldung noch die Kosten verdecken. Erwartet werden sofort 1800 CR Kosten und 0 CR Rest.
