# Illustrierte Menüs

Menü.unity und PauseMenu.unity sowie ihre Canvas-Prefabs verwenden die vorhandenen gezeichneten Landschafts-, Pergament-, Rahmen- und Symbolgrafiken. Einstellungen haben umschaltbare Seiten für Tastenbelegung und Audio; Hilfe bietet Grundlagen und die bestehende scrollbare Anleitung. Speicherplätze, Erfolge und Bestätigungen behalten ihre vorhandene Datenanbindung.

Die Vorlage wird mit den vorhandenen Einzelgrafiken umgesetzt. Nicht implementierte Kategorien wie Schwierigkeit und Dash werden nicht als funktionslose Einstellungen angeboten. Schrift, Details und Anordnung sind eine Annäherung an die Vorlage; Save-Thumbnails und Schul-Logos wurden nicht ergänzt.

Editor: Tools > Rhythmancy > Apply Illustrated Menus speichert beide Szenen und überschreibt die zugehörigen Canvas-Prefabs. Vorher offene Szenen speichern. Das Werkzeug ist für die bestehende Menühierarchie vorgesehen. Die Seitenwechsel werden von IllustratedMenuTabs gesteuert; Layouts sind in den Szenen editierbar.

Prüfung: Unity-Batchimport und Kompilierung, Rendering der Hauptmenü-Unterseiten bei 1920 × 1080. Vorschauen unter Captures/IllustratedMenus. Kein vollständiger neuer interaktiver Save-/Load-/Rebinding-Test. Die Vorschauen sind Editor-Renderings, daher zeigen sie noch keine zur Laufzeit aktualisierten Spielstanddaten.

## Hauptmenü nach separater Referenz

Das Hauptmenü verwendet das Original-Logo oben, sieben Navigationsbuttons links und die Informationskarte rechts. MenuDestinationPreview aktualisiert Titel, Beschreibung und Symbol bei PointerEnter und Select (Maus bzw. Tastatur/Gamepad). Ein Hover löst keine Navigation aus. Die bestehende Button-Verkabelung bleibt erhalten. Der Editor-Prüflauf kontrolliert die Info-Zuordnung für alle sichtbaren, interaktiven Buttons; MainMenuPanel.png zeigt den Standardzustand Spielen.

## Game Over

Bei 0 HP öffnet PauseMenuController das Resources-Prefab IllustratedGameOver. Der bisherige GameOver-Bildschirm bleibt als Fallback erhalten. Der neue Bildschirm verwendet Landschaft, Rankenrahmen und Informationskarte des Hauptmenüs, mit Game-Over-Titel und den Aktionen Nochmal versuchen, Hauptmenü und Beenden. Hover und Tastaturauswahl aktualisieren die rechte Karte. Die Canvas-Sortierung 200 überdeckt das Gameplay; Zeit bleibt während der Anzeige angehalten.

Nochmal versuchen lädt die aktuelle Gameplay-Szene neu und stellt die Zeit auf 1. Die bisherige Speicher-/Ladelogik der Spielfigur bleibt maßgeblich: Ein zur Szene passender Spielstand kann beim Szenenstart wieder angewendet werden. Es wird kein Spielstand geschrieben. Hauptmenü lädt das konfigurierte Rückkehrziel; Beenden schließt den Build bzw. beendet im Editor den Play-Modus.

Prüfung: Unity-Kompilierung und Rendering unter Captures/IllustratedMenus/GameOver.png erfolgreich. Kein vollständiger interaktiver Sterben-/Retry-Test durchgeführt.

## Verbindliche Gestaltungswünsche des Nutzers

- Hauptmenü: Original-Rhythmancy-Logo oben, Navigationsbuttons mit Symbolen links, großes Pergament-Infokästchen rechts. Kein einzelner zentraler Buttonkasten. Referenz: Main-Menü_Aussehen.png.
- Das rechte Kästchen erklärt bei Hover oder Auswahl, wohin der jeweilige Button führt und welche Funktion er ausführt.
- GameOver-Menü: gleicher visueller Aufbau wie das Hauptmenü, oben „Game Over“ statt des Logos; erste Aktion „Nochmal versuchen“. Weitere vorhandene Aktionen: Hauptmenü und Beenden. Es erscheint automatisch beim Tod.
- Landschaftshintergrund, gezeichnete Rankenrahmen, Pergamentflächen und vorhandene eigene Symbolgrafiken bilden den gemeinsamen Menüstil.
- Diese Vorgaben sollen bei zukünftigen Menüänderungen erhalten bleiben (ausdrücklicher Nutzerwunsch: „merk dir das“).
