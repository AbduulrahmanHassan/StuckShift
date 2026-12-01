using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using StuckShift.Player;
using StuckShift.Shared;
using StuckShift.UI;

/// <summary>
/// The Shift gamble (Dev 4).
///
/// Every GeneratorSettings.gambleEveryFloors floors the climb pauses for a countdown.
/// Press Shift during it → multiplier x2 (GameEvents.GambleAccepted).
/// Do nothing → run unchanged (GameEvents.GambleIgnored).
///
/// Only fires events. ScoreManager, the HUD, the countdown UI, CameraShake,
/// ZoneController and RisingFloorHazard already listen and react.
/// </summary>
public class ShiftGambleController : MonoBehaviour
{
    [Header("REFERENCES")]
    [SerializeField] private GeneratorSettings settings;

    [Tooltip("Countdown length comes from here, so the gameplay timer and the countdown bar always match.")]
    [SerializeField] private UISettings uiSettings;

    [Tooltip("Frozen during the countdown so the choice can never kill.")]
    [SerializeField] private PlayerMotor player;

    private int nextGambleFloor;
    private int multiplier = 1;
    private bool isGambling;
    private bool isDead;

    /// <summary>True while the countdown is running.</summary>
    public bool IsGambling => isGambling;

    private void Awake()
    {
        if (settings == null || uiSettings == null || player == null)
        {
            Debug.LogError("ShiftGambleController: assign GeneratorSettings, UISettings and PlayerMotor.", this);
            enabled = false;
            return;
        }

        ResetRun();
    }

    private void OnEnable()
    {
        GameEvents.RunStarted += ResetRun;
        GameEvents.FloorChanged += OnFloorChanged;
        GameEvents.PlayerDied += OnPlayerDied;
    }

    private void OnDisable()
    {
        GameEvents.RunStarted -= ResetRun;
        GameEvents.FloorChanged -= OnFloorChanged;
        GameEvents.PlayerDied -= OnPlayerDied;
    }

    private void ResetRun()
    {
        StopAllCoroutines();

        multiplier = 1;   // TASKS.md: multiplier resets to x1 every run
        nextGambleFloor = settings.gambleEveryFloors;
        isGambling = false;
        isDead = false;

        if (player != null) player.IsMovementEnabled = true;
    }

    private void OnFloorChanged(int floor)
    {
        if (isDead || isGambling) return;
        if (floor < nextGambleFloor) return;

        // ">=" so a combo that jumps from 98 to 102 still triggers the floor-100 gamble.
        // Move the target past this floor so each gamble happens only once.
        while (nextGambleFloor <= floor)
        {
            nextGambleFloor += settings.gambleEveryFloors;
        }

        StartCoroutine(RunGamble());
    }

    private IEnumerator RunGamble()
    {
        isGambling = true;
        player.IsMovementEnabled = false;
        GameEvents.RaiseGambleStarted();

        float remaining = uiSettings.countdownDuration;
        bool accepted = false;

        while (remaining > 0f)
        {
            if (ShiftPressedThisFrame())
            {
                accepted = true;
                break;
            }

            remaining -= Time.deltaTime;
            yield return null;
        }

        if (accepted)
        {
            multiplier *= 2;
            GameEvents.RaiseGambleAccepted(multiplier);
        }
        else
        {
            GameEvents.RaiseGambleIgnored();
        }

        player.IsMovementEnabled = true;
        isGambling = false;
    }

    private static bool ShiftPressedThisFrame()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return false;

        return keyboard.leftShiftKey.wasPressedThisFrame ||
               keyboard.rightShiftKey.wasPressedThisFrame;
    }

    private void OnPlayerDied(int floor, int finalMultiplier, int finalScore)
    {
        // Can't happen mid-countdown (everything is frozen), but never gamble after death.
        isDead = true;
    }
}
