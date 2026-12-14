using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using RhythmWitchClone.Audio;

namespace RhythmWitchClone.Gameplay
{
    /// <summary>
    /// Demo-Szene für Beatmaps: Song + Beatmap-JSON reinziehen, Play drücken - die Beat-Lane
    /// spielt die Noten genau passend zum Song. Unabhängig vom LevelManager.
    ///
    /// Setup: auf ein leeres GameObject in der Demo-Szene. "Beat Lane" = der BeatLaneController
    /// der Szene (leer lassen = wird automatisch gesucht).
    /// Gibt es keinen AudioManager (Szene direkt gestartet), wird automatisch einer erzeugt -
    /// dann ohne Treffer-Sounds. Für Sounds das AudioManager-Objekt/Prefab mit in die Szene legen.
    /// </summary>
    [DefaultExecutionOrder(10000)] // LateUpdate nach allen anderen Skripten (z.B. dem, das die Spur dem Spieler folgen lässt)
    public class BeatmapDemo : MonoBehaviour
    {
        [Header("Song + Beatmap")]
        [Tooltip("Der Song (WAV/OGG), zu dem die Beatmap gemacht wurde.")]
        [SerializeField] private AudioClip song;
        [Tooltip("Die .json-Datei aus dem Beatmap-Editor.")]
        [SerializeField] private TextAsset beatmapJson;
        [Tooltip("AN = Song + Noten wiederholen sich endlos.")]
        [SerializeField] private bool loopSong = true;
        [Tooltip("Automatisch: Beatmap mit 1 Spur = zufällige Tasten, mehrere Spuren = Spur 1 ist die 1. Taste der Lane-Keys-Liste usw.")]
        [SerializeField] private BeatLaneController.BeatmapKeyMode keyMode = BeatLaneController.BeatmapKeyMode.Automatic;

        [Header("Szene")]
        [Tooltip("BeatLaneController der Szene. Leer = wird automatisch gesucht.")]
        [SerializeField] private BeatLaneController beatLane;
        [Tooltip("Mit dieser Taste startet die Beatmap von vorne.")]
        [SerializeField] private Key restartKey = Key.R;
        [Tooltip("AN = die Spur bleibt fest an ihrer Bildschirm-Position, auch wenn sie sonst dem Spieler folgt. " +
                 "Sonst wirken die Noten schneller, wenn man nach links läuft, und langsamer nach rechts.")]
        [SerializeField] private bool keepLaneFixedOnScreen = true;

        private RectTransform _pinnedLane;
        private Vector3 _pinnedPosition;   // Overlay-Canvas: Bildschirm-Position, sonst Position relativ zur Kamera
        private Transform _pinCamera;      // null = Overlay-Canvas

        private IEnumerator Start()
        {
            if (beatLane == null) beatLane = FindFirstObjectByType<BeatLaneController>();
            if (beatLane == null)
            {
                Debug.LogError("BeatmapDemo: Kein BeatLaneController in der Szene gefunden.");
                yield break;
            }

            if (AudioManager.Instance == null)
            {
                Debug.LogWarning("BeatmapDemo: Kein AudioManager in der Szene - es wird einer erzeugt (ohne Treffer-Sounds). " +
                                 "Für Sounds das AudioManager-Objekt aus der ersten Szene mit hier reinlegen.");
                new GameObject("AudioManager (Demo)").AddComponent<AudioManager>();
            }

            // Einen Frame warten, damit der BeatLaneController (Start) und der AudioManager fertig eingerichtet sind.
            yield return null;
            PinLane();
            StartDemo();
        }

        /// <summary>Merkt sich, wo die Spur gerade auf dem Bildschirm ist.</summary>
        private void PinLane()
        {
            _pinnedLane = beatLane.LaneContainer;
            if (_pinnedLane == null) return;

            Canvas canvas = _pinnedLane.GetComponentInParent<Canvas>();
            Canvas root = canvas != null ? canvas.rootCanvas : null;
            bool overlay = root == null || root.renderMode == RenderMode.ScreenSpaceOverlay;
            Camera camera = !overlay && root.worldCamera != null ? root.worldCamera : Camera.main;

            _pinCamera = overlay || camera == null ? null : camera.transform;
            _pinnedPosition = _pinCamera == null ? _pinnedLane.position : _pinCamera.InverseTransformPoint(_pinnedLane.position);
        }

        /// <summary>
        /// Setzt die Spur jeden Frame zurück an ihre feste Bildschirm-Position (nach allen anderen
        /// Skripten) - so laufen die Noten immer gleich schnell, egal wohin der Spieler geht.
        /// </summary>
        private void LateUpdate()
        {
            if (!keepLaneFixedOnScreen || _pinnedLane == null) return;
            _pinnedLane.position = _pinCamera == null ? _pinnedPosition : _pinCamera.TransformPoint(_pinnedPosition);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current[restartKey].wasPressedThisFrame) StartDemo();
        }

        private void StartDemo()
        {
            if (beatLane == null) return;
            if (song == null || beatmapJson == null)
            {
                Debug.LogError("BeatmapDemo: Song und/oder Beatmap Json fehlen im Inspector.");
                return;
            }

            if (!beatLane.StartBeatmap(beatmapJson.text, song, loopSong, keyMode))
            {
                Debug.LogError("BeatmapDemo: Beatmap konnte nicht gestartet werden (Details stehen in der Konsole darüber).");
            }
        }
    }
}