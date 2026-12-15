# Wald-Tilemap

Der Boden in Tutorial, Tutorial Level, SafeZone und Stage2–Stage5 ist eine echte Unity-Tilemap:
`Handdrawn Forest Map / Forest Grid / Ground Tilemap`.

- 24 × 20 Zellen, je 3 × 2,7 Welteinheiten; Gesamtfläche 72 × 54.
- Das Grid ist um 90° gedreht, damit es auf der XZ-Spielebene liegt.
- `Ground.jpeg` ist eine separate Kopie des ursprünglichen Map-Backgrounds, im Sprite Editor in 4 × 2 Sprites aufgeteilt. Die Original-Assets bleiben erhalten.
- Acht Boden-Tiles bilden zusammen ein vollständiges Motiv. Die Palette zeigt sie in der passenden Anordnung; für das bisherige Muster den ganzen 4×2-Block auswählen.

## Bearbeiten

1. Eine der Waldszenen öffnen und `Ground Tilemap` auswählen.
2. `Window > 2D > Tile Palette` öffnen und `Forest Palette` auswählen.
3. Boden-Tiles auswählen und mit dem Pinsel in der Szene malen. Für die XZ-Ebene die Szenenansicht von oben verwenden.

Die sieben zusätzlichen Deko-Tiles stammen aus Baum, Busch01, Busch2, Blume, Stein01, Stein2 und NotenStein. Auf der Boden-Tilemap liegen sie flach und ersetzen die jeweilige Boden-Zelle. Für zusätzliche Bodendeko eine eigene Tilemap unter demselben Grid anlegen und etwas über den Boden setzen. Die bestehenden aufrechten Bäume und Hindernisse bleiben deshalb als separate Objekte mit ihren bisherigen 3D-Kollisionen bestehen.

Die Tile-Assets selbst erzeugen keine Kollisionen: Das Spiel verwendet 3D-Physik. Der vorhandene Boden-BoxCollider und die Waldbegrenzung bleiben erhalten. Bei einer Vergrößerung der Spielfläche diese ebenfalls anpassen.

`Tools > Rhythmancy > Create Forest Tilemaps` konvertiert alte Waldszenen und lässt bereits vorhandene Tilemaps unverändert. `Build Handdrawn Gameplay` erstellt wie bisher die Karte neu und erzeugt dabei ebenfalls eine Tilemap; manuelle Kartenänderungen werden bei diesem vollständigen Neuaufbau ersetzt.

## Kollisionen der bestehenden Waldobjekte

Die sieben Waldszenen enthalten feste Stamm-Collider für Bäume und BoxCollider für größere Steine (ab 0,6 Welteinheiten Bildhöhe). Kleine Streusteine und Blumen sind reine Deko. Busch-Trigger bremsen Spieler und Gegner auf 80 % Lauftempo; überlappende Büsche verstärken den Effekt nicht. Beim Verlassen oder Deaktivieren des Buschs entfällt die Verlangsamung.

`Tools > Rhythmancy > Configure Forest Collisions` richtet diese Komponenten an den vorhandenen separaten Waldobjekten ein. Neu gemalte Deko-Tiles sind weiterhin rein visuell; diese Einrichtung betrifft die aufrechten Waldobjekte, nicht automatisch jede zusätzliche Palette-Zelle.

Der automatisierte Play-Modus-Test `ForestCollisionRuntimeChecks.Run` prüft alle festen Wald-Collider in jeder der sieben Szenen mit dem Spieler und allen vier Gegner-Prefabs aus mehreren Richtungen sowie mit schnellen Bewegungen. Die Prüfung isoliert jeweils einen Collider, damit Nachbarhindernisse keinen fehlenden Collider verdecken. Zusätzlich werden freies Bewegen und die Produktions-Bewegungsmethoden innerhalb/außerhalb eines Buschs geprüft. Ergebnisse: `Captures/forest-collision-playmode.txt`.
