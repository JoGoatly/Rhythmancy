# Notenblätter und Buffs

## Aufbau

`MusicSheetClass` ist das Enum für ATK (Rot), DEF (Blau) und SPC (Orange). Jede Kategorie besitzt im `MusicSheetCatalog` eine eigene `MusicSheetCategory`-Instanz mit einer Liste von `MusicSheetDefinition`-Assets. Jedes Notenblatt ist ein ScriptableObject mit eigener stabiler ID, Namen, Musik, Grafik und Buff-Konfiguration. Gemeinsames Verhalten wird durch die Daten ausgewählt; drei fast identische abgeleitete C#-Klassen sind dafür nicht erforderlich.

Katalog: `Assets/Resources/MusicSheetCatalog.asset`

| Kategorie | Notenblatt | Wirkung | Mana |
| --- | --- | --- | --- |
| ATK / Rot | Starter ATK | Bestehender Schadens-/Reichweitenbonus | Bisheriger Verbrauch |
| DEF / Blau | Starter DEF | Bestehender Schutz und periodische Heilung | Bisheriger Verbrauch |
| DEF / Blau | Lied des Schutzes (`DefenseShield.asset`) | 50 % weniger erlittener Schaden, maximal 5 Sekunden | 30 einmalig |
| DEF / Blau | Lied der Heilung (`DefenseFullHeal.asset`) | Sofort volles Leben | 70 einmalig |
| SPC / Orange | Starter SPC | Bestehende Schockwelle mit Rückstoß/Betäubung | Volles Mana |

## Eigene Lieder anlegen

1. Im Project-Fenster `Create > Rhythmancy > Notenblatt` wählen.
2. Eine eindeutige ID, den Namen und `Sheet Class` setzen.
3. Das Asset der passenden Liste im Katalog zuweisen. Die `Sheet Class` muss zur Liste passen.
4. Für ATK/DEF die Wirkungsart wählen:
   - `Sustained`: bis zum Abwählen oder bis das laufend verbrauchte Mana aufgebraucht ist.
   - `Timed`: höchstens `Duration` Sekunden, durch Kartenwechsel oder Abwählen vorzeitig beendbar.
   - `Instant`: einmalige Heilung; `Heal To Full` für Vollheilung oder `Healing Amount` für eine feste HP-Zahl. Hinterlässt keinen dauerhaften Schutz-/Angriffsbonus.
5. `Activation Mana Cost` wird beim Aktivieren einmalig bezahlt. `Mana Drain Per Second` ist zusätzlich laufender Verbrauch für Sustained/Timed; für die beiden Beispiele ist er 0.
6. `Damage Reduction` ist ein Anteil: 0,5 bedeutet 50 %. `Aura Damage Bonus`, `Aura Radius Bonus`, Heilmenge und Heilintervall sind pro Lied einstellbar. SPC verwendet seine eigenen Schockwellenfelder und benötigt weiterhin volles Mana.
7. Optional einen AudioClip unter `Selected Music` zuweisen. Die Beispiel-Assets erzeugen keine neuen Musikdateien.

Bei zu wenig Mana wird nichts bezahlt oder angewendet; eine bereits aktive Karte bleibt erhalten. Über `MainCharacter` kann weiterhin genau ein Notenblatt pro Kategorie ausgerüstet werden. Es ist höchstens eine dauerhafte/zeitbegrenzte Karte gleichzeitig aktiv. Solange eine solche Karte aktiv ist, regeneriert Mana wie bisher nicht. Pause hält die Wirkungsdauer an. Ein vorausbezahlter Schutz ohne laufenden Verbrauch funktioniert auch dann fünf Sekunden lang, wenn die Aktivierung das letzte Mana verbraucht hat.

## In Unity ausprobieren

Im Play-Modus den Spieler auswählen. Im `MainCharacter`-Inspector unter „Notenblätter im Play-Modus ausprobieren“ das gewünschte Lied ausrüsten. Anschließend die zugehörige Karten-Taste drücken oder die Karte anklicken (Standard DEF: 1, ATK: 2, SPC: 3). Die zwei Beispiele sind zum Ausprobieren von Anfang an verfügbar, ersetzen aber nicht automatisch das bisherige Starter-DEF-Blatt.

Die Kartentexte werden aus den tatsächlichen Asset-Werten erzeugt, einschließlich Kategorienfarbe, Dauer und Mana-Kosten. `Description` ist ein zusätzlicher Autorentext; Änderungen daran verändern keinen Buff.

## Prüfung

`MusicSheetBuffRuntimeChecks.Run` prüft im echten Unity-Play-Modus die Kategorien, Farben, Schadensberechnung, zeitliche Begrenzung, beide Mana-Kosten, Ablehnung bei zu wenig Mana, Verhalten bei exakt ausreichendem Mana, Vollheilung, Wechsel und Bereinigung sowie geänderte Asset-Werte. Die Zeitablauf-Grenzfälle werden dabei gezielt über die Produktions-Timer-Methode angesteuert. Testbericht: `Captures/music-sheet-buff-tests.txt`.
