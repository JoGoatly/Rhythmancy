using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using TMPro;
using RhythmWitchClone.Audio;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace RhythmWitchClone.Gameplay
{
    /// <summary>
    /// Rhythmus-Spur oberhalb des Spielers (UI): Noten wandern von rechts nach links durch eine
    /// Reihe, jede Note verlangt eine bestimmte Taste. Trifft man die richtige Taste, während die
    /// Note die feste Hit-Zone (links) erreicht, gibt's Perfekt/Gut/OK je nach Genauigkeit, sonst
    /// Schlecht. Ersetzt das frühere kreisförmige Bälle-System, funktioniert aber nach demselben
    /// Grundprinzip: BPM-synchron (bei gleichmäßigem Tastendruck im Takt trifft man IMMER),
    /// Kollision über die echte Icon-Größe statt eines künstlichen Toleranz-Fensters.
    ///
    /// Setup:
    /// - Kommt auf das Spieler-Root-GameObject (wie vorher das Bälle-Script).
    /// - "Lane Keys": eine Liste - für jede Note eine Taste + ein Icon-Bild + eine eigene, noch
    ///   ungenutzte "Note Aura Images"-Liste (Notenbilder für die spätere farbige Aura um den
    ///   Spieler, wenn genau diese Taste getroffen wird). Maximal 8 gleichzeitig aktive Noten,
    ///   der Abstand zwischen ihnen passt sich automatisch an die Anzahl an (durch das
    ///   "Tasten-Anzahl"-Upgrade steuerbar, wiederholt die Tasten-Liste bei Bedarf).
    /// - "Lane Container": ein RectTransform im Canvas mit Pivot/Anchor links-mittig (0, 0.5) -
    ///   markiert die volle Breite der Spur. Rechter Rand = wo Noten erscheinen, "Hit Zone Offset
    ///   From Left" = fester Abstand vom linken Rand, an dem getroffen werden muss.
    /// - "Feedback Text": wie gehabt, ein TextMeshProUGUI im Canvas für Perfekt/Gut/OK/Schlecht.
    /// </summary>
    public class BeatLaneController : MonoBehaviour
    {
        [System.Serializable]
        public class LaneKeyDefinition
        {
            [Tooltip("Das Zeichen, das gedrückt werden muss - z.B. 'Z'. Wird zur Laufzeit layoutabhängig aufgelöst (funktioniert also korrekt auf QWERTZ-, QWERTY- und anderen Tastaturen, nicht nur auf deiner eigenen).")]
            public char requiredCharacter = 'A';
            public Sprite icon;
            [Tooltip("Farbe der Schockwellen-Aura, wenn diese Taste getroffen wird - am besten passend zur Icon-Farbe wählen.")]
            public Color auraColor = Color.white;
            [Tooltip("Ziehe hier ein komplettes, in 'Multiple' gesliceltes Spritesheet rein - alle darin enthaltenen Einzel-Sprites werden automatisch als Noten-Streusel für die Aura übernommen.")]
            public Texture2D noteSpriteSheet;

            // Wird automatisch aus noteSpriteSheet befüllt (siehe OnValidate) - im Inspector
            // ausgeblendet, da es rein intern verwaltet wird und nur unnötig Platz wegnehmen würde.
            [HideInInspector] public List<Sprite> noteAuraImages = new List<Sprite>();
        }

        [Header("Tasten")]
        [Tooltip("Ein Eintrag = ein Zeichen mit Icon + eigener Noten-Aura-Bilderliste. Reihenfolge bestimmt die Reihenfolge in der Spur.")]
        [SerializeField] private List<LaneKeyDefinition> laneKeys = new List<LaneKeyDefinition>();

        [Header("Spur (UI)")]
        [Tooltip("RectTransform im Canvas mit Pivot/Anchor links-mittig (0, 0.5) - markiert die volle Breite der Spur.")]
        [SerializeField] private RectTransform laneContainer;
        [SerializeField] private float noteIconSize = 64f;

        [Header("Ziel-Markierung (manuell im Editor platziert)")]
        [Tooltip("Selbst gebautes/positioniertes RectTransform als Kind von 'Lane Container', das die Hit-Zone markiert. Die X-Position bestimmt automatisch, wo getroffen werden muss - einfach im Editor an die gewünschte Stelle ziehen.")]
        [SerializeField] private RectTransform hitZoneMarker;

        [Header("Takt")]
        [Tooltip("Schläge pro Minute. Die Geschwindigkeit wird automatisch so berechnet, dass bei gleichmäßigem Tastendruck exakt in diesem Takt IMMER eine Note auf der Hit-Zone steht - unabhängig von der Tasten-Anzahl.")]
        [SerializeField] private float beatsPerMinute = 120f;

        [Header("Musik-Sync")]
        [Tooltip("AN = die Noten laufen nicht mehr nach eigener Uhr, sondern exakt nach der Abspielposition der " +
                 "aktuellen Musik (AudioManager). Jede Note trifft die Hit-Zone genau auf einem Schlag des Songs. " +
                 "Beats Per Minute muss dafür dem Tempo des Songs entsprechen.")]
        [SerializeField] private bool syncToMusic;
        [Tooltip("Zeitpunkt (Sekunden) des ersten Schlags im Song. Zum Feinjustieren: Kommen die Noten zu früh " +
                 "an der Hit-Zone an, Wert erhöhen - kommen sie zu spät, Wert verringern (auch negativ möglich).")]
        [SerializeField] private float musicBeatOffset;

        [Header("Beatmap (startet der LevelManager, wenn beim Level Song + Beatmap-JSON eingetragen sind)")]
        [Tooltip("Sekunden, die eine Note vom rechten Rand bis zur Hit-Zone braucht. Kleiner = Noten schneller und weiter auseinander.")]
        [SerializeField] private float beatmapNoteTravelTime = 2f;
        [Tooltip("Feinjustierung in Sekunden: Kommen die Noten zu FRÜH an der Hit-Zone an (vor dem Schlag), Wert erhöhen " +
                 "(z.B. 0.03) - kommen sie zu SPÄT, Wert verringern (auch negativ möglich).")]
        [SerializeField] private float beatmapOffset;
        [Tooltip("Mindestens so viele Sekunden Stille vor dem Song, damit man sich auf die ersten Noten einstellen kann.")]
        [SerializeField] private float beatmapStartDelay = 1f;
        [Tooltip("Höhe des Halte-Balkens bei langen Noten (Anteil der Icon-Größe).")]
        [SerializeField, Range(0.1f, 1f)] private float holdTailHeight = 0.35f;
        [Tooltip("So viele Sekunden vor dem Ende einer Halte-Note darf man schon loslassen, ohne dass es als Fehler zählt.")]
        [SerializeField] private float holdReleaseTolerance = 0.12f;

        [Header("Genauigkeit")]
        [Tooltip("Ab welchem Anteil der halben Icon-Größe (0-1) ein Treffer noch als 'Perfekt' zählt (0 = exakte Mitte).")]
        [SerializeField] private float perfectHitRatio = 0.3f;
        [Tooltip("Ab welchem Anteil der halben Icon-Größe (0-1) ein Treffer noch als 'Gut' zählt. Ab 1.0 (Icon-Rand) ist es kein Treffer mehr.")]
        [SerializeField] private float goodHitRatio = 0.6f;

        [Header("Treffereffekt")]
        [SerializeField] private float hitScaleMultiplier = 1.3f;
        [SerializeField] private float hitFlashDuration = 0.2f;
        [SerializeField] private float hitFlashBrightness = 4f;

        [Header("Feedback-Text (UI, im Canvas)")]
        [Tooltip("TextMeshProUGUI-Objekt in einem Canvas für Perfekt/Gut/OK/Schlecht. Position/Größe/Font stellst du ganz normal per RectTransform im Editor ein.")]
        [SerializeField] private TMP_Text feedbackText;
        [SerializeField] private float feedbackDuration = 0.7f;
        [Tooltip("Wie weit der Text (in UI-Pixeln) beim Ausklingen nach oben wandert.")]
        [SerializeField] private float feedbackRiseDistance = 20f;
        [Tooltip("Maximale zufällige Neigung (Grad) beim Erscheinen, für den 'hingeworfen'-Effekt.")]
        [SerializeField] private float feedbackMaxTiltDegrees = 15f;

        private Vector2 _feedbackBaseAnchoredPos;
        private float _feedbackTimer;

        private class LaneNote
        {
            public RectTransform Transform;
            public Image IconImage;
            public int KeyIndex;
            public float PositionOffset;
            public bool JudgedThisPass;
            public float FlashTimer;
            public Vector2 BaseSize;
            public float PreviousPosition; // für die Erkennung eines abgeschlossenen Umlaufs (-> neue Zufalls-Taste)
        }

        private readonly List<LaneNote> _notes = new List<LaneNote>();
        private float _currentBasePosition;
        private float _moveSpeed;
        private float _speedMultiplier = 1f; // z.B. Endlos-Modus: wird pro Welle schneller

        // Musik-Sync: Schläge aus früheren Song-Durchläufen (damit die Noten beim Loop nicht springen)
        private float _musicLoopBeats;
        private float _lastSongBeats;
        private AudioClip _lastSyncedClip;

        /// <summary>True, wenn die Noten gerade der Musik folgen (Sync an UND es läuft Musik).</summary>
        public bool IsSyncedToMusic => syncToMusic && GetSyncMusicSource() != null;
        private float _laneLength;
        private PlayerController _player; // für den Projektil-Abschuss bei Treffer, automatisch vom selben GameObject geholt
        private KeyControl[] _resolvedKeyControls;

#if UNITY_EDITOR
        /// <summary>
        /// Läuft automatisch im Editor bei jeder Inspector-Änderung. Sobald bei einem Tasten-
        /// Eintrag ein "Note Sprite Sheet" zugewiesen ist, werden alle darin enthaltenen
        /// Einzel-Sprites automatisch in "Note Aura Images" übernommen - kein manuelles
        /// Einzeln-Reinziehen mehr nötig. Nur Editor-Code, wird beim Build automatisch entfernt.
        /// </summary>
        private void OnValidate()
        {
            foreach (LaneKeyDefinition keyDefinition in laneKeys)
            {
                if (keyDefinition.noteSpriteSheet == null) continue;

                string path = AssetDatabase.GetAssetPath(keyDefinition.noteSpriteSheet);
                if (string.IsNullOrEmpty(path)) continue;

                Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
                List<Sprite> sprites = new List<Sprite>();
                foreach (Object asset in assets)
                {
                    if (asset is Sprite sprite)
                    {
                        sprites.Add(sprite);
                    }
                }

                if (sprites.Count > 0)
                {
                    keyDefinition.noteAuraImages = sprites;
                }
            }
        }
#endif

        private void Start()
        {
            _player = GetComponent<PlayerController>();

            if (laneContainer != null)
            {
                // Erzwingt den Pivot links-mittig, unabhängig davon, was im Editor eingestellt ist -
                // die gesamte Positions-Rechnung (Spawn rechts, Hit-Zone-Abstand von links) geht
                // davon aus, dass anchoredPosition.x = 0 der linken Kante entspricht.
                laneContainer.pivot = new Vector2(0f, laneContainer.pivot.y);
            }

            Canvas.ForceUpdateCanvases(); // stellt sicher, dass laneContainer.rect schon die echte Breite hat
            SpawnNotes();
            ResolveKeyControls();

            if (feedbackText != null)
            {
                _feedbackBaseAnchoredPos = feedbackText.rectTransform.anchoredPosition;
                feedbackText.gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            if (_beatmapActive)
            {
                UpdateBeatmap();
            }
            else
            {
                UpdateNotePositionsAndAnimation();
                HandleHitInput();
            }
            UpdateFeedbackText();
        }

        /// <summary>
        /// Blendet die Spur (Noten + Ziel-Linie) komplett ein/aus und pausiert die komplette
        /// Logik dieses Skripts (z.B. während die Level-/Upgrade-Auswahl in der Safe Zone offen ist).
        /// </summary>
        // 0 = alle Tasten aus laneKeys; sonst nur die ersten N (z.B. Endlos-Modus: anfangs wenige Tasten).
        private int _activeKeyCount;

        /// <summary>Anzahl der aktuell benutzten Tasten (die ersten N aus der Lane-Keys-Liste).</summary>
        public int ActiveKeyCount => _activeKeyCount > 0 ? Mathf.Min(_activeKeyCount, laneKeys.Count) : laneKeys.Count;
        public int TotalKeyCount => laneKeys.Count;

        /// <summary>
        /// Begrenzt die zufällig vorkommenden Tasten auf die ersten "count" Einträge der Lane-Keys-Liste
        /// (Reihenfolge im Inspector = Reihenfolge, in der neue Tasten dazukommen). 0 = alle.
        /// Noten mit einer Taste, die gerade nicht mehr erlaubt ist, bekommen sofort eine neue.
        /// </summary>
        /// <summary>Tempo-Faktor für die Noten (1 = normal, 1.3 = 30 % schneller). Wirkt sofort.</summary>
        public void SetSpeedMultiplier(float multiplier)
        {
            _speedMultiplier = Mathf.Max(0.1f, multiplier);
        }

        public float SpeedMultiplier => _speedMultiplier;

        public void SetActiveKeyCount(int count)
        {
            _activeKeyCount = Mathf.Max(0, count);
            foreach (LaneNote note in _notes)
            {
                if (note.KeyIndex >= ActiveKeyCount) AssignRandomKey(note);
            }

            foreach (BeatmapLaneNote note in _beatmapNotes)
            {
                if (note.State == BeatmapNoteState.Waiting && note.KeyIndex >= ActiveKeyCount)
                    ApplyBeatmapKey(note, Random.Range(0, ActiveKeyCount));
            }
        }

        public void SetActive(bool isActive)
        {
            enabled = isActive;

            foreach (LaneNote note in _notes)
            {
                if (note.Transform != null) note.Transform.gameObject.SetActive(isActive);
            }

            foreach (BeatmapLaneNote note in _beatmapNotes)
            {
                if (note.Root != null) note.Root.gameObject.SetActive(isActive);
            }

            if (hitZoneMarker != null) hitZoneMarker.gameObject.SetActive(isActive);

            if (!isActive && feedbackText != null)
            {
                feedbackText.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Zerstört alle vorhandenen Noten und erzeugt sie neu (z.B. falls sich die Lane-Keys-Liste
        /// zur Laufzeit geändert hat). Aktuell nirgends automatisch aufgerufen, aber öffentlich
        /// verfügbar für später.
        /// </summary>
        public void RefreshNoteCount()
        {
            foreach (LaneNote note in _notes)
            {
                if (note.Transform != null) Destroy(note.Transform.gameObject);
            }
            _notes.Clear();

            if (_beatmapActive) return; // die Beatmap bestimmt die Noten selbst
            SpawnNotes();
        }

        private void SpawnNotes()
        {
            if (laneKeys.Count == 0 || laneContainer == null) return;

            // Anzahl = einfach alle konfigurierten Tasten, keine Begrenzung/Upgrade-Kopplung mehr.
            int count = laneKeys.Count;

            _laneLength = laneContainer.rect.width;

            // Geschwindigkeit so berechnen, dass der Zeitabstand zwischen zwei aufeinanderfolgenden
            // "Note steht auf der Hit-Zone"-Momenten exakt einer Taktlänge (60 / BPM Sekunden) entspricht.
            _moveSpeed = (_laneLength / count) * (beatsPerMinute / 60f);

            for (int i = 0; i < count; i++)
            {
                int keyIndex = Random.Range(0, ActiveKeyCount); // welche Taste zuerst kommt, ist zufällig

                GameObject noteObject = new GameObject($"Note_{i}", typeof(RectTransform), typeof(Image));
                noteObject.transform.SetParent(laneContainer, worldPositionStays: false);

                RectTransform rectTransform = noteObject.GetComponent<RectTransform>();
                rectTransform.anchorMin = new Vector2(0f, 0.5f);
                rectTransform.anchorMax = new Vector2(0f, 0.5f);
                rectTransform.pivot = new Vector2(0.5f, 0.5f);
                rectTransform.sizeDelta = new Vector2(noteIconSize, noteIconSize);

                Image image = noteObject.GetComponent<Image>();
                image.raycastTarget = false; // Noten sollen keine UI-Klicks blockieren
                image.sprite = laneKeys[keyIndex].icon;

                float positionOffset = i * (_laneLength / count);

                _notes.Add(new LaneNote
                {
                    Transform = rectTransform,
                    IconImage = image,
                    KeyIndex = keyIndex,
                    PositionOffset = positionOffset,
                    BaseSize = rectTransform.sizeDelta,
                    PreviousPosition = positionOffset // Startwert = Position im allerersten Frame
                });
            }
        }

        private void UpdateNotePositionsAndAnimation()
        {
            if (_laneLength <= 0f) return;

            if (!TryUpdateBasePositionFromMusic())
            {
                _currentBasePosition = Mathf.Repeat(_currentBasePosition + _moveSpeed * _speedMultiplier * Time.deltaTime, _laneLength);
            }

            float hitZonePosition = GetHitZonePosition();

            foreach (LaneNote note in _notes)
            {
                float position = Mathf.Repeat(_currentBasePosition + note.PositionOffset, _laneLength);

                // Ein Sprung von "kurz vor laneLength" auf "kurz nach 0" bedeutet: die Note ist
                // gerade komplett einmal durchgelaufen (wieder am Spawnpunkt angekommen) -> neue
                // Zufalls-Taste auswürfeln, kein Duplikat-Check nötig.
                if (position < note.PreviousPosition)
                {
                    AssignRandomKey(note);
                }
                note.PreviousPosition = position;

                float xLocal = _laneLength - position; // position 0 (gerade gespawnt, rechts) -> x = laneLength (rechter Rand)
                note.Transform.anchoredPosition = new Vector2(xLocal, note.Transform.anchoredPosition.y);

                float delta = GetShortestDistance(position, hitZonePosition);
                if (Mathf.Abs(delta) > noteIconSize * 0.5f)
                {
                    note.JudgedThisPass = false; // Note hat die Hit-Zone verlassen -> beim nächsten Durchgang wieder treffbar
                }

                UpdateHitAnimation(note);
            }
        }

        /// <summary>
        /// Würfelt für eine Note eine neue, zufällige Taste (samt passendem Icon) aus - wird bei
        /// jedem abgeschlossenen Umlauf aufgerufen. Bewusst ohne Prüfung auf Wiederholungen
        /// (dieselbe Taste darf mehrfach hintereinander vorkommen).
        /// </summary>
        private void AssignRandomKey(LaneNote note)
        {
            if (laneKeys.Count == 0) return;

            int newKeyIndex = Random.Range(0, ActiveKeyCount);
            note.KeyIndex = newKeyIndex;

            if (note.IconImage != null)
            {
                note.IconImage.sprite = laneKeys[newKeyIndex].icon;
            }
        }

        /// <summary>
        /// Kürzester (vorzeichenbehafteter) Abstand zweier Positionen entlang der Spur, unter
        /// Berücksichtigung des Umlaufs (analog zu Mathf.DeltaAngle, nur für eine lineare Schleife
        /// statt Grad 0-360).
        /// </summary>
        private AudioSource GetSyncMusicSource()
        {
            if (AudioManager.Instance == null) return null;
            AudioSource source = AudioManager.Instance.MusicSource;
            return source != null && source.clip != null && source.isPlaying ? source : null;
        }

        /// <summary>
        /// Musik-Sync: Position der Noten direkt aus der Abspielzeit des Songs berechnen.
        /// Jede Note steht genau dann auf der Hit-Zone, wenn im Song ein Schlag ist.
        /// Wird der Song schneller abgespielt (pitch, z.B. Endlos-Modus), laufen die Noten automatisch mit.
        /// False = kein Sync möglich (aus, keine Musik, pausiert) -> normale Bewegung.
        /// </summary>
        private bool TryUpdateBasePositionFromMusic()
        {
            if (!syncToMusic) return false;
            AudioSource music = GetSyncMusicSource();
            if (music == null) return false;
            if (Time.timeScale <= 0f) return true; // pausiert: Noten bleiben stehen

            // neuer Song -> Zählung zurücksetzen
            if (music.clip != _lastSyncedClip)
            {
                _lastSyncedClip = music.clip;
                _musicLoopBeats = 0f;
                _lastSongBeats = 0f;
            }

            float songTime = music.timeSamples / (float)music.clip.frequency; // genauer als music.time
            float songBeats = (songTime - musicBeatOffset) * beatsPerMinute / 60f;

            // Song ist von vorne gestartet (Loop): bisherige Schläge aufaddieren, damit nichts springt
            if (songBeats < _lastSongBeats - 1f)
            {
                _musicLoopBeats += Mathf.Ceil(_lastSongBeats);
            }
            _lastSongBeats = songBeats;

            int count = Mathf.Max(1, _notes.Count);
            float spacing = _laneLength / count;
            float totalBeats = _musicLoopBeats + songBeats;
            _currentBasePosition = Mathf.Repeat(GetHitZonePosition() + totalBeats * spacing, _laneLength);
            return true;
        }

        private float GetShortestDistance(float position, float target)
        {
            return Mathf.Repeat(position - target + _laneLength / 2f, _laneLength) - _laneLength / 2f;
        }

        /// <summary>
        /// Liest die "Position" (im gleichen 0..laneLength Wertebereich wie die Noten) der Hit-Zone
        /// direkt aus der manuell im Editor platzierten Markierung (hitZoneMarker.anchoredPosition.x
        /// entspricht "Abstand von links", siehe SpawnNotes/UpdateNotePositionsAndAnimation).
        /// </summary>
        private float GetHitZonePosition()
        {
            float offsetFromLeft = hitZoneMarker != null ? hitZoneMarker.anchoredPosition.x : 0f;
            return _laneLength - offsetFromLeft;
        }

        private void UpdateHitAnimation(LaneNote note)
        {
            if (note.FlashTimer <= 0f) return;

            note.FlashTimer -= Time.deltaTime;
            float t = Mathf.Clamp01(note.FlashTimer / hitFlashDuration); // 1 = gerade getroffen, 0 = Effekt vorbei

            note.Transform.sizeDelta = Vector2.Lerp(note.BaseSize, note.BaseSize * hitScaleMultiplier, t);

            if (note.IconImage != null)
            {
                float brightness = Mathf.Lerp(1f, hitFlashBrightness, t);
                Color flashColor = Color.white * brightness;
                flashColor.a = 1f;
                note.IconImage.color = flashColor;
            }
        }

        /// <summary>
        /// Sucht für jede konfigurierte "Lane Key"-Zeichen die tatsächlich passende physische
        /// Taste auf dem AKTUELLEN Tastatur-Layout (per KeyControl.displayName statt fester
        /// Key-Enum-Position). Löst damit das klassische QWERTZ/QWERTY-Vertauschungsproblem
        /// (z.B. Y/Z), das Unitys Key-Enum sonst hätte, weil dieses eine feste physische
        /// US-Layout-Position beschreibt statt des tatsächlich gedruckten Zeichens.
        /// Läuft einmalig beim Start - falls sich das Tastatur-Layout während des Spiels ändert,
        /// müsste man das erneut aufrufen (kommt in der Praxis quasi nie vor).
        /// </summary>
        private void ResolveKeyControls()
        {
            _resolvedKeyControls = new KeyControl[laneKeys.Count];

            for (int i = 0; i < laneKeys.Count; i++)
            {
                _resolvedKeyControls[i] = FindKeyControlForCharacter(laneKeys[i].requiredCharacter);

                if (_resolvedKeyControls[i] == null)
                {
                    Debug.LogWarning($"BeatLaneController: Keine Taste für Zeichen '{laneKeys[i].requiredCharacter}' auf der aktuellen Tastatur gefunden.");
                }
            }
        }

        private KeyControl FindKeyControlForCharacter(char targetChar)
        {
            if (Keyboard.current == null) return null;

            foreach (KeyControl control in Keyboard.current.allKeys)
            {
                string displayName = control.displayName;
                if (!string.IsNullOrEmpty(displayName) && displayName.Length == 1
                    && char.ToUpperInvariant(displayName[0]) == char.ToUpperInvariant(targetChar))
                {
                    return control;
                }
            }

            return null;
        }

        private void HandleHitInput()
        {
            if (Keyboard.current == null || _laneLength <= 0f || _resolvedKeyControls == null) return;

            float hitZonePosition = GetHitZonePosition();

            for (int k = 0; k < laneKeys.Count; k++)
            {
                KeyControl control = _resolvedKeyControls[k];
                if (control == null || !control.wasPressedThisFrame) continue;

                LaneNote bestCandidate = null;
                float bestRatio = float.MaxValue;

                foreach (LaneNote note in _notes)
                {
                    if (note.JudgedThisPass || note.KeyIndex != k) continue;

                    float position = Mathf.Repeat(_currentBasePosition + note.PositionOffset, _laneLength);
                    float absDistance = Mathf.Abs(GetShortestDistance(position, hitZonePosition));
                    float ratio = absDistance / (noteIconSize * 0.5f); // 0 = exakte Mitte, 1 = gerade noch am Rand berührt

                    if (ratio <= 1f && ratio < bestRatio)
                    {
                        bestRatio = ratio;
                        bestCandidate = note;
                    }
                }

                if (bestCandidate != null)
                {
                    RegisterHit(bestCandidate, bestRatio);
                }
                else
                {
                    ShowFeedback("Schlecht");
                    if (AudioManager.Instance != null) AudioManager.Instance.PlayMissHitSound();
                }
            }
        }

        private void RegisterHit(LaneNote note, float hitRatio)
        {
            note.JudgedThisPass = true;
            note.FlashTimer = hitFlashDuration;

            string rating = hitRatio <= perfectHitRatio ? "Perfekt"
                : hitRatio <= goodHitRatio ? "Gut"
                : "OK";

            ShowFeedback(rating);
            PlayHitSound(rating);

            // Löst die Schockwellen-Aura aus (der eigentliche Schaden) - Farbe + Noten-Streusel
            // kommen von der getroffenen Taste. hitRatio steuert dort den Schaden
            // (0 = exakte Mitte = voller Schaden, 1 = Rand des Icons = kaum Schaden).
            if (_player != null)
            {
                LaneKeyDefinition keyDefinition = laneKeys[note.KeyIndex];
                _player.TriggerAuraHit(keyDefinition.auraColor, keyDefinition.noteAuraImages, hitRatio);
            }
        }

        private void PlayHitSound(string rating)
        {
            if (AudioManager.Instance == null) return;

            switch (rating)
            {
                case "Perfekt":
                    AudioManager.Instance.PlayPerfectHitSound();
                    break;
                case "Gut":
                    AudioManager.Instance.PlayGoodHitSound();
                    break;
                default:
                    AudioManager.Instance.PlayOkHitSound();
                    break;
            }
        }

        private void ShowFeedback(string rating)
        {
            if (feedbackText == null) return;

            feedbackText.text = rating;
            feedbackText.rectTransform.anchoredPosition = _feedbackBaseAnchoredPos;

            float randomTilt = Random.Range(-feedbackMaxTiltDegrees, feedbackMaxTiltDegrees);
            feedbackText.rectTransform.localRotation = Quaternion.Euler(0f, 0f, randomTilt);

            Color c = feedbackText.color;
            c.a = 1f;
            feedbackText.color = c;
            feedbackText.gameObject.SetActive(true);
            _feedbackTimer = feedbackDuration;
        }

        private void UpdateFeedbackText()
        {
            if (feedbackText == null) return;
            if (_feedbackTimer <= 0f)
            {
                if (feedbackText.gameObject.activeSelf) feedbackText.gameObject.SetActive(false);
                return;
            }

            _feedbackTimer -= Time.deltaTime;
            float t = Mathf.Clamp01(_feedbackTimer / feedbackDuration);

            feedbackText.rectTransform.anchoredPosition =
                _feedbackBaseAnchoredPos + Vector2.up * ((1f - t) * feedbackRiseDistance);

            Color c = feedbackText.color;
            c.a = t;
            feedbackText.color = c;
        }

        // ------------------------------------------------------------------
        // Beatmap-Modus: Noten kommen genau zu den Zeitpunkten aus einer JSON-Datei
        // (aus dem Beatmap-Editor). Gestartet vom LevelManager, wenn beim Level ein Song
        // und eine Beatmap eingetragen sind. Ohne Beatmap läuft alles wie bisher.
        // ------------------------------------------------------------------

        public enum BeatmapKeyMode
        {
            [InspectorName("Automatisch")] Automatic,
            [InspectorName("Zufällige Tasten")] Random,
            [InspectorName("Spur = Taste")] LaneIsKey
        }

        // Aufbau der JSON-Datei (Felder, die das Spiel nicht braucht, werden einfach ignoriert).
        [System.Serializable]
        public class BeatmapFile
        {
            public string title;
            public float bpm;
            public float offset;
            public int lanes = 1;
            public float length;
            public List<BeatmapFileNote> notes = new List<BeatmapFileNote>();
        }

        [System.Serializable]
        public class BeatmapFileNote
        {
            public float time;     // Sekunden ab Song-Anfang
            public float beat;
            public int lane;
            public float duration; // > 0 = Halte-Note
        }

        private enum BeatmapNoteState { Waiting, Holding, Done, Missed }

        private class BeatmapLaneNote
        {
            public RectTransform Root;
            public RectTransform Icon;
            public Image IconImage;
            public RectTransform Tail;
            public Image TailImage;
            public int KeyIndex;
            public double Time;     // Zeitpunkt inkl. Song-Wiederholungen
            public float Duration;
            public BeatmapNoteState State;
            public bool Failed;     // Halte-Note zu früh losgelassen
            public float FlashTimer;
        }

        private readonly List<BeatmapLaneNote> _beatmapNotes = new List<BeatmapLaneNote>();
        private bool _beatmapActive;
        private BeatmapFileNote[] _beatmapSource;
        private AudioClip _beatmapSong;
        private bool _beatmapLoop;
        private bool _beatmapRandomKeys;
        private double _beatmapClipLength;
        private bool _beatmapMusicStarted;
        private float _beatmapLeadIn;
        private double _beatmapTime;          // aktuelle Song-Zeit, durchgehend über Wiederholungen
        private int _beatmapLoopIndex;
        private double _beatmapLastRawTime;
        private int _beatmapNextIndex;
        private int _beatmapNextLoop;
        private bool _beatmapPausedMusic;
        private float _beatmapPauseTimer;

        /// <summary>True, solange die Noten aus einer Beatmap kommen.</summary>
        public bool IsBeatmapActive => _beatmapActive;

        /// <summary>Die Spur (RectTransform), in der die Noten laufen.</summary>
        public RectTransform LaneContainer => laneContainer;

        /// <summary>
        /// Startet eine Beatmap: entfernt die normalen Noten, wartet kurz (Stille), startet dann
        /// den Song über den AudioManager und lässt jede Note genau zu ihrem Zeitpunkt auf der
        /// Hit-Zone ankommen. False = konnte nicht gestartet werden (Fehler in der Konsole).
        /// </summary>
        public bool StartBeatmap(string json, AudioClip song, bool loop, BeatmapKeyMode keyMode)
        {
            if (song == null || string.IsNullOrEmpty(json)) return false;
            if (AudioManager.Instance == null)
            {
                Debug.LogWarning("BeatLaneController: Kein AudioManager in der Szene - Beatmap braucht ihn für den Song.");
                return false;
            }
            if (laneKeys.Count == 0 || laneContainer == null) return false;

            BeatmapFile file;
            try
            {
                file = JsonUtility.FromJson<BeatmapFile>(json);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"BeatLaneController: Beatmap-JSON konnte nicht gelesen werden: {e.Message}");
                return false;
            }
            if (file == null || file.notes == null || file.notes.Count == 0)
            {
                Debug.LogError("BeatLaneController: Die Beatmap enthält keine Noten.");
                return false;
            }

            StopBeatmap(false);

            // normale (gleichmäßige) Noten entfernen
            foreach (LaneNote note in _notes)
            {
                if (note.Transform != null) Destroy(note.Transform.gameObject);
            }
            _notes.Clear();

            Canvas.ForceUpdateCanvases();
            _laneLength = laneContainer.rect.width;

            file.notes.Sort((a, b) => a.time.CompareTo(b.time));
            _beatmapSource = file.notes.ToArray();
            _beatmapSong = song;
            _beatmapLoop = loop;
            _beatmapClipLength = song.samples / (double)song.frequency;
            _beatmapRandomKeys = keyMode == BeatmapKeyMode.Random ||
                                 (keyMode == BeatmapKeyMode.Automatic && file.lanes <= 1);
            _beatmapLoopIndex = 0;
            _beatmapLastRawTime = 0;
            _beatmapNextIndex = 0;
            _beatmapNextLoop = 0;
            _beatmapMusicStarted = false;
            _beatmapPausedMusic = false;
            _beatmapPauseTimer = 0f;

            // Vorlauf: Song erst starten, wenn auch die erste Note den ganzen Weg von rechts zurücklegen kann.
            _beatmapLeadIn = Mathf.Max(beatmapStartDelay, GetBeatmapSpawnLeadTime() - _beatmapSource[0].time);
            _beatmapTime = -_beatmapLeadIn - beatmapOffset;
            AudioManager.Instance.StopMusic();

            _beatmapActive = true;
            Debug.Log($"BeatLaneController: Beatmap '{file.title}' gestartet - {_beatmapSource.Length} Noten, {file.lanes} Spur(en), " +
                      (_beatmapRandomKeys ? "zufällige Tasten." : "Spur = Taste."));
            return true;
        }

        /// <summary>Beendet die Beatmap. respawnNormalNotes = danach wieder die normalen, gleichmäßigen Noten.</summary>
        public void StopBeatmap(bool respawnNormalNotes = true)
        {
            if (_beatmapPausedMusic && AudioManager.Instance != null) AudioManager.Instance.ResumeMusic();
            _beatmapPausedMusic = false;

            foreach (BeatmapLaneNote note in _beatmapNotes)
            {
                if (note.Root != null) Destroy(note.Root.gameObject);
            }
            _beatmapNotes.Clear();

            bool wasActive = _beatmapActive;
            _beatmapActive = false;

            if (wasActive && respawnNormalNotes && _notes.Count == 0)
            {
                SpawnNotes();
                if (!enabled)
                {
                    foreach (LaneNote note in _notes) note.Transform.gameObject.SetActive(false);
                }
            }
        }

        private void UpdateBeatmap()
        {
            AudioManager audio = AudioManager.Instance;
            if (audio == null || _laneLength <= 0f)
            {
                StopBeatmap();
                return;
            }
            AudioSource music = audio.MusicSource;

            // Pause (Pausenmenü): Song mit anhalten, sonst laufen Song und Noten danach auseinander.
            // Kurze Verzögerung, damit ein extrem kurzes Anhalten nicht jedes Mal die Musik stoppt.
            if (Time.timeScale <= 0f)
            {
                _beatmapPauseTimer += Time.unscaledDeltaTime;
                if (_beatmapPauseTimer > 0.1f && !_beatmapPausedMusic && _beatmapMusicStarted &&
                    music.clip == _beatmapSong && music.isPlaying && !audio.IsMusicPaused())
                {
                    audio.PauseMusic();
                    _beatmapPausedMusic = true;
                }
                return;
            }
            _beatmapPauseTimer = 0f;
            if (_beatmapPausedMusic)
            {
                _beatmapPausedMusic = false;
                audio.ResumeMusic();
            }

            if (!UpdateBeatmapTime(audio, music)) return;

            SpawnUpcomingBeatmapNotes();
            UpdateBeatmapNotes();
            HandleBeatmapInput();
        }

        /// <summary>Aktualisiert die Song-Zeit. False = Noten diesen Frame nicht bewegen (angehalten oder beendet).</summary>
        private bool UpdateBeatmapTime(AudioManager audio, AudioSource music)
        {
            if (!_beatmapMusicStarted)
            {
                _beatmapLeadIn -= Time.deltaTime;
                if (_beatmapLeadIn > 0f)
                {
                    _beatmapTime = -_beatmapLeadIn - beatmapOffset;
                    return true;
                }

                audio.PlayLevelMusic(_beatmapSong, _beatmapLoop);
                _beatmapMusicStarted = true;
                _beatmapLastRawTime = 0;
                _beatmapTime = -beatmapOffset;
                return true;
            }

            // Kurz andere Musik (z.B. Karten-Musik): Noten bleiben stehen, bis der Song weiterläuft.
            if (music.clip != _beatmapSong) return false;

            // Song ohne Wiederholung ist zu Ende -> wieder normale Noten.
            if (!music.isPlaying && !audio.IsMusicPaused())
            {
                StopBeatmap();
                return false;
            }

            if (!music.isPlaying) return true; // Musik von Hand pausiert: Noten bleiben stehen

            double raw = music.timeSamples / (double)music.clip.frequency;
            if (raw < _beatmapLastRawTime - _beatmapClipLength * 0.5) _beatmapLoopIndex++; // Song startet von vorne
            _beatmapLastRawTime = raw;

            double actual = _beatmapLoopIndex * _beatmapClipLength + raw - beatmapOffset;

            // Die Abspielposition springt nur in kleinen Audio-Puffer-Schritten - mit der Frame-Zeit
            // glätten, damit die Noten flüssig laufen. Bei größerer Abweichung direkt springen.
            double predicted = _beatmapTime + Time.unscaledDeltaTime * music.pitch;
            _beatmapTime = System.Math.Abs(actual - predicted) > 0.08 ? actual : predicted + (actual - predicted) * 0.1;
            return true;
        }

        private float GetHitZoneX() => hitZoneMarker != null ? hitZoneMarker.anchoredPosition.x : 0f;

        /// <summary>Tempo der Beatmap-Noten in UI-Pixeln pro Sekunde.</summary>
        private float GetBeatmapPixelsPerSecond()
        {
            float distance = Mathf.Max(1f, _laneLength - GetHitZoneX());
            return distance / Mathf.Max(0.1f, beatmapNoteTravelTime) * _speedMultiplier;
        }

        /// <summary>So viele Sekunden vor ihrem Zeitpunkt erscheint eine Note am rechten Rand.</summary>
        private float GetBeatmapSpawnLeadTime()
        {
            return (Mathf.Max(1f, _laneLength - GetHitZoneX()) + noteIconSize) / GetBeatmapPixelsPerSecond();
        }

        private void SpawnUpcomingBeatmapNotes()
        {
            double spawnUntil = _beatmapTime + GetBeatmapSpawnLeadTime();

            for (int safety = 0; safety < 256; safety++)
            {
                if (_beatmapNextIndex >= _beatmapSource.Length)
                {
                    if (!_beatmapLoop) return;
                    _beatmapNextIndex = 0;
                    _beatmapNextLoop++;
                }

                BeatmapFileNote data = _beatmapSource[_beatmapNextIndex];
                double time = _beatmapNextLoop * _beatmapClipLength + data.time;
                if (time > spawnUntil) return;

                _beatmapNextIndex++;
                if (time + data.duration < _beatmapTime - 0.5) continue; // längst vorbei (z.B. Spur war ausgeblendet)
                SpawnBeatmapNote(data, time);
            }
        }

        private void SpawnBeatmapNote(BeatmapFileNote data, double time)
        {
            GameObject rootObject = new GameObject("BeatmapNote", typeof(RectTransform));
            rootObject.transform.SetParent(laneContainer, false);
            RectTransform root = (RectTransform)rootObject.transform;
            root.anchorMin = new Vector2(0f, 0.5f);
            root.anchorMax = new Vector2(0f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = Vector2.zero;

            BeatmapLaneNote note = new BeatmapLaneNote
            {
                Root = root,
                Time = time,
                Duration = Mathf.Max(0f, data.duration),
                State = BeatmapNoteState.Waiting
            };

            // Halte-Note: farbiger Balken nach rechts (zuerst erzeugt = hinter dem Icon)
            if (note.Duration > 0.05f)
            {
                GameObject tailObject = new GameObject("HoldTail", typeof(RectTransform), typeof(Image));
                tailObject.transform.SetParent(root, false);
                note.Tail = (RectTransform)tailObject.transform;
                note.Tail.anchorMin = new Vector2(0.5f, 0.5f);
                note.Tail.anchorMax = new Vector2(0.5f, 0.5f);
                note.Tail.pivot = new Vector2(0f, 0.5f);
                note.Tail.anchoredPosition = Vector2.zero;
                note.TailImage = tailObject.GetComponent<Image>();
                note.TailImage.raycastTarget = false;
            }

            GameObject iconObject = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconObject.transform.SetParent(root, false);
            note.Icon = (RectTransform)iconObject.transform;
            note.Icon.sizeDelta = new Vector2(noteIconSize, noteIconSize);
            note.IconImage = iconObject.GetComponent<Image>();
            note.IconImage.raycastTarget = false;

            int keyIndex = _beatmapRandomKeys ? Random.Range(0, ActiveKeyCount) : Mathf.Abs(data.lane) % ActiveKeyCount;
            ApplyBeatmapKey(note, keyIndex);

            _beatmapNotes.Add(note);
        }

        private void ApplyBeatmapKey(BeatmapLaneNote note, int keyIndex)
        {
            note.KeyIndex = Mathf.Clamp(keyIndex, 0, laneKeys.Count - 1);
            LaneKeyDefinition key = laneKeys[note.KeyIndex];
            if (note.IconImage != null) note.IconImage.sprite = key.icon;
            if (note.TailImage != null)
            {
                Color tailColor = key.auraColor;
                tailColor.a = 0.55f;
                note.TailImage.color = tailColor;
            }
        }

        private void UpdateBeatmapNotes()
        {
            float hitX = GetHitZoneX();
            float pixelsPerSecond = GetBeatmapPixelsPerSecond();
            float halfIcon = noteIconSize * 0.5f;

            for (int i = _beatmapNotes.Count - 1; i >= 0; i--)
            {
                BeatmapLaneNote note = _beatmapNotes[i];
                if (note.Root == null)
                {
                    _beatmapNotes.RemoveAt(i);
                    continue;
                }

                float x = hitX + (float)(note.Time - _beatmapTime) * pixelsPerSecond;
                float tailLength = note.Duration * pixelsPerSecond;

                if (note.State == BeatmapNoteState.Holding)
                {
                    // Kopf bleibt auf der Hit-Zone stehen, der Balken wird kürzer.
                    float remaining = (float)(note.Time + note.Duration - _beatmapTime);
                    x = hitX;
                    tailLength = Mathf.Max(0f, remaining * pixelsPerSecond);

                    if (remaining <= 0f) CompleteHold(note);
                    else if (!IsLaneKeyHeld(note.KeyIndex))
                    {
                        if (remaining <= holdReleaseTolerance) CompleteHold(note);
                        else FailHold(note);
                    }
                }
                else if (note.State == BeatmapNoteState.Waiting && x < hitX - halfIcon)
                {
                    // verpasst: blasser, läuft weiter nach links raus
                    note.State = BeatmapNoteState.Missed;
                    SetBeatmapNoteAlpha(note, 0.35f);
                }

                if (note.State == BeatmapNoteState.Done)
                {
                    x = hitX;
                    tailLength = 0f;
                }

                note.Root.anchoredPosition = new Vector2(x, 0f);
                if (note.Tail != null) note.Tail.sizeDelta = new Vector2(tailLength, noteIconSize * holdTailHeight);

                if (!AnimateBeatmapNote(note) || (note.State == BeatmapNoteState.Missed && x + tailLength < -noteIconSize))
                {
                    Destroy(note.Root.gameObject);
                    _beatmapNotes.RemoveAt(i);
                }
            }
        }

        /// <summary>Treffer-/Halte-Effekt. False = Note ist fertig und kann weg.</summary>
        private bool AnimateBeatmapNote(BeatmapLaneNote note)
        {
            if (note.State != BeatmapNoteState.Holding && note.State != BeatmapNoteState.Done) return true;

            note.FlashTimer -= Time.deltaTime;
            float t = Mathf.Clamp01(note.FlashTimer / Mathf.Max(0.01f, hitFlashDuration)); // 1 = gerade getroffen
            Vector2 baseSize = new Vector2(noteIconSize, noteIconSize);

            if (note.State == BeatmapNoteState.Holding)
            {
                // wie bei den normalen Noten: kurz größer + heller, dann leicht leuchtend halten
                note.Icon.sizeDelta = Vector2.Lerp(baseSize, baseSize * hitScaleMultiplier, t);
                Color holdColor = Color.white * Mathf.Lerp(1.5f, hitFlashBrightness, t);
                holdColor.a = 1f;
                note.IconImage.color = holdColor;
                return true;
            }

            // Fertig: aufploppen und ausblenden (zu früh losgelassen: nur ausblenden)
            if (note.Failed)
            {
                SetBeatmapNoteAlpha(note, t * 0.5f);
            }
            else
            {
                note.Icon.sizeDelta = Vector2.Lerp(baseSize * hitScaleMultiplier, baseSize, t);
                Color flashColor = Color.white * Mathf.Lerp(1f, hitFlashBrightness, t);
                flashColor.a = t;
                note.IconImage.color = flashColor;
                if (note.TailImage != null)
                {
                    Color tailColor = note.TailImage.color;
                    tailColor.a = 0.55f * t;
                    note.TailImage.color = tailColor;
                }
            }
            return note.FlashTimer > 0f;
        }

        private void SetBeatmapNoteAlpha(BeatmapLaneNote note, float alpha)
        {
            if (note.IconImage != null) note.IconImage.color = new Color(1f, 1f, 1f, alpha);
            if (note.TailImage != null)
            {
                Color tailColor = note.TailImage.color;
                tailColor.a = 0.55f * alpha;
                note.TailImage.color = tailColor;
            }
        }

        private bool IsLaneKeyHeld(int keyIndex)
        {
            if (_resolvedKeyControls == null || keyIndex < 0 || keyIndex >= _resolvedKeyControls.Length) return false;
            KeyControl control = _resolvedKeyControls[keyIndex];
            return control != null && control.isPressed;
        }

        private void HandleBeatmapInput()
        {
            if (Keyboard.current == null || _resolvedKeyControls == null) return;

            float hitX = GetHitZoneX();
            float pixelsPerSecond = GetBeatmapPixelsPerSecond();
            float halfIcon = noteIconSize * 0.5f;

            for (int k = 0; k < _resolvedKeyControls.Length; k++)
            {
                KeyControl control = _resolvedKeyControls[k];
                if (control == null || !control.wasPressedThisFrame) continue;

                // Gleiche Regel wie bei den normalen Noten: Treffer, solange das Icon die Hit-Zone berührt.
                BeatmapLaneNote best = null;
                float bestRatio = float.MaxValue;
                foreach (BeatmapLaneNote note in _beatmapNotes)
                {
                    if (note.State != BeatmapNoteState.Waiting || note.KeyIndex != k) continue;

                    float x = hitX + (float)(note.Time - _beatmapTime) * pixelsPerSecond;
                    float ratio = Mathf.Abs(x - hitX) / halfIcon;
                    if (ratio <= 1f && ratio < bestRatio)
                    {
                        bestRatio = ratio;
                        best = note;
                    }
                }

                if (best != null)
                {
                    RegisterBeatmapHit(best, bestRatio);
                }
                else
                {
                    ShowFeedback("Schlecht");
                    if (AudioManager.Instance != null) AudioManager.Instance.PlayMissHitSound();
                }
            }
        }

        private void RegisterBeatmapHit(BeatmapLaneNote note, float hitRatio)
        {
            string rating = hitRatio <= perfectHitRatio ? "Perfekt"
                : hitRatio <= goodHitRatio ? "Gut"
                : "OK";

            ShowFeedback(rating);
            PlayHitSound(rating);
            TriggerBeatmapAura(note, hitRatio);

            note.FlashTimer = hitFlashDuration;
            note.State = note.Duration > 0.05f ? BeatmapNoteState.Holding : BeatmapNoteState.Done;
        }

        /// <summary>Halte-Note bis zum Ende gehalten: zweiter Treffer (perfekt).</summary>
        private void CompleteHold(BeatmapLaneNote note)
        {
            ShowFeedback("Perfekt");
            PlayHitSound("Perfekt");
            TriggerBeatmapAura(note, 0f);
            note.State = BeatmapNoteState.Done;
            note.FlashTimer = hitFlashDuration;
        }

        /// <summary>Halte-Note zu früh losgelassen.</summary>
        private void FailHold(BeatmapLaneNote note)
        {
            ShowFeedback("Schlecht");
            if (AudioManager.Instance != null) AudioManager.Instance.PlayMissHitSound();
            note.State = BeatmapNoteState.Done;
            note.Failed = true;
            note.FlashTimer = hitFlashDuration;
            note.Icon.sizeDelta = new Vector2(noteIconSize, noteIconSize);
        }

        private void TriggerBeatmapAura(BeatmapLaneNote note, float hitRatio)
        {
            if (_player == null) return;
            LaneKeyDefinition key = laneKeys[note.KeyIndex];
            _player.TriggerAuraHit(key.auraColor, key.noteAuraImages, hitRatio);
        }
    }
}