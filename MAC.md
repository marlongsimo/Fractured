# Fractured 0.12.0 auf dem Mac

Das ZIP enthält ein Unity-Projekt. Der erste Build braucht einen Apple-Silicon-Mac mit angemeldetem Benutzer und grafischer Sitzung. Danach läuft die App ohne Unity Hub. Für den lokalen Test brauchst du kein Apple-Zertifikat.

## 1. Einmalig vorbereiten

1. ZIP in Downloads entpacken. Im Ordner Fractured liegen Assets, Mac und ProjectSettings.
2. [Unity Hub](https://unity.com/download) installieren, anmelden und eine gültige Unity-Lizenz aktivieren. [Unity 6000.0.85f2 über Hub installieren](unityhub://6000.0.85f2/b028303d8e7d) oder im [Archiv](https://unity.com/releases/editor/archive) wählen. Die Apple-Silicon-Ausgabe mit macOS-Unterstützung für Mono verwenden. Mono ist beim Mac-Editor üblicherweise enthalten. Das Projekt verwendet den Built-in Renderer.
3. Im Terminal mit `xcode-select -p` die Entwicklertools prüfen. Fehlen sie, `xcode-select --install` ausführen und die Installation abwarten. Für die spätere Weitergabe empfiehlt sich aktuelles Xcode. Einmal öffnen, Lizenz bestätigen und Zusatzkomponenten installieren.
4. Fractured im Unity-Editor schließen. Hub darf offen bleiben. Für den Test das MacBook wach und entsperrt lassen.

## 2. Bauen und starten

```bash
cd ~/Downloads/Fractured
bash Mac/build.sh && open Builds/macOS/Fractured.app
```

Der erste Import und die Shader-Kompilierung können länger dauern. Das Skript baut für ARM64 mit Metal. Es signiert lokal, öffnet das Spiel für einen kurzen automatischen Test und beendet den Testlauf wieder. Anschließend wird die DMG erstellt. Der Befehl oben startet danach das Spiel für dich. Für den lokalen Bau erfolgt keine Übermittlung zur Notarisierung.

Unter `Builds/macOS/` liegen Fractured.app, Fractured-0.12.0-arm64.dmg und die SHA-256-Prüfsumme. Die DMG im Finder öffnen und Fractured nach Programme ziehen. Die lokale Ad-hoc-Signatur dient dem Test auf dem eigenen Mac. Für andere Macs den Release-Weg verwenden. Nach jedem erfolgreichen Durchlauf ersetzen die neuen Dateien die vorherigen derselben Version.

Der Starttest prüft Metal, Versionsnummer, Menü, Heldenbilder und Moduswechsel mit allen drei Helden. Er öffnet auch die Einstellungen. Bitte selbst Mausfang, Schießen, Nachladen, das Kaufen und den Wechsel über Esc prüfen. Einstellungen speichern und nach einem Neustart kontrollieren. Für das MacBook Air zunächst Mittel, 1920 × 1080 und 60 FPS wählen. Bei längeren Runden mit der FPS-Anzeige prüfen, wie sich das lüfterlose Gerät verhält. 60 FPS sind ein Ziel.

## 3. Einmalig für die Weitergabe einrichten

Für den Direktdownload brauchst du eine aktive Mitgliedschaft im Apple Developer Program und eine **Developer ID Application** mit privatem Schlüssel. In Xcode unter Settings → Accounts das Team auswählen und unter Manage Certificates das Zertifikat anlegen, sofern es noch fehlt. Je nach Team benötigt das den Account Holder. Vorhandene Identitäten anzeigen und ein Profil im Schlüsselbund anlegen.

```bash
security find-identity -v -p codesigning
xcrun notarytool store-credentials "Fractured-Notary"
```

Bei der interaktiven Einrichtung Apple Account, Team-ID und ein [app-spezifisches Passwort](https://account.apple.com/) verwenden. Zugangsdaten, privaten Schlüssel und Zertifikatsexporte ausschließlich auf dem Mac behalten. Das Profil muss im Schlüsselbund des Benutzers liegen, der den Build startet.

## 4. Signieren und von Apple prüfen lassen

Den vollständigen Namen aus der Liste oben übernehmen. Den vorgeschlagenen Bundle-Identifier bei Bedarf vor der ersten Weitergabe anpassen und danach beibehalten.

```bash
cd ~/Downloads/Fractured
export DEVELOPER_ID_APPLICATION='Developer ID Application: DEIN NAME (TEAMID)'
export NOTARY_PROFILE='Fractured-Notary'
export FRACTURED_BUNDLE_ID='com.marlongsimo.fractured'
bash Mac/build.sh --release
```

Nur mit `--release` gehen die komprimierte App und die DMG an Apples Notardienst. Das Skript signiert eingebetteten Code und die App mit Hardened Runtime. Für Unity Mono erlaubt Mac/Mono.plist JIT und unsignierten ausführbaren Speicher. Nach dem Starttest prüft das Skript Apples Antwort, heftet die Tickets an App und DMG und kontrolliert Gatekeeper und die Prüfsumme. Nur nach erfolgreichem Abschluss die erzeugte DMG weitergeben. Das Skript veröffentlicht nichts im App Store, auf GitHub oder auf der Downloadseite.

```bash
cd Builds/macOS
shasum -a 256 -c Fractured-0.12.0-arm64.dmg.sha256
```

## 5. GitHub Actions

Die Datei `.github/workflows/fractured.yml` wird nach dem Hochladen des vollständigen Projekts aktiv. Pushes auf main und Pull Requests laufen auf GitHub unter Ubuntu. Sie testen die Spiellogik, prüfen die Shellsyntax und simulieren den Paketbau. Auf main und bei manuellem Start entsteht zusätzlich ein Quellarchiv. Artefakte bleiben sieben Tage verfügbar.

Für das öffentliche Repository den Mac-Build lokal ausführen. Die optionale Automatisierung auf eigener Hardware ist auf eine **private Kopie** beschränkt. Einen persönlichen Mac mit Signaturschlüsseln niemals als Runner an ein öffentliches Repository hängen.

1. Vollständigen, geprüften Stand einschließlich .github in ein privates Repository mit geschütztem main übernehmen. Schreibrechte auf vertrauenswürdige Personen beschränken.
2. Unter Settings → Environments die Umgebung `mac-build` anlegen und Freigabe sowie Zugriff auf main beschränken. Die drei obigen Variablennamen als Environment variables eintragen. Im Repository stehen nur Profilname, Zertifikatsname und Bundle-ID.
3. Auf einem isolierten Apple-Silicon-Mac zuerst lokal testen. Unter Settings → Actions → Runners einen macOS-ARM64-Runner mit zusätzlichem Label `fractured` einrichten. Im angemeldeten Benutzerkonto mit Unity-Lizenz, grafischer Sitzung und entsperrtem Schlüsselbund starten. Beim ersten Signieren mögliche Schlüsselbundabfragen lokal beantworten.
4. In Actions → Fractured → Run workflow auf main die Mac-Option setzen. Die zweite Option nur für die Übermittlung an Apple aktivieren. DMG und Prüfsumme erscheinen im Artefakt Fractured-Apple-Silicon.

## Fehlersuche

- Bei abweichendem Hub-Pfad vor dem Build `export UNITY_EDITOR='/eigener/Pfad/Unity.app/Contents/MacOS/Unity'` setzen.
- Bei Import- oder Compilerfehlern in Builds/macOS/Unity.log den ersten Fehler suchen. Das Projekt bei Bedarf mit der festgelegten Editorversion einmal in Hub öffnen, importieren lassen und wieder schließen. Active Input Handling auf Input Manager (Old) oder Both stellen.
- Bei Problemen mit dem Starttest Builds/macOS/Player-test.log prüfen. Das normale Spiel schreibt in ~/Library/Logs unter dem Firmen- und Produktnamen.
- Bei abgelehnter Notarisierung die ID aus der Ausgabe mit `xcrun notarytool log ID --keychain-profile "Fractured-Notary"` prüfen. Bei fehlenden Tools Xcode unter Settings → Locations als Command Line Tools auswählen.
- Die reine App lässt sich im Unity-Editor über Tools → Fractured → Build macOS (Apple Silicon) bauen. Anschließend im Projektordner mit `bash Mac/package.sh` oder `bash Mac/package.sh --release` verpacken.
