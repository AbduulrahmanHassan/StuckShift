using System;
using System.Collections.Generic;
using UnityEngine;
using StuckShift.Shared;

namespace StuckShift.UI
{
    public sealed class SFXManager : MonoBehaviour
    {
        [Header("Audio Output")]
        [SerializeField] private AudioSource audioSource;

        [Header("Audio Clips Mapped By ID")]
        [SerializeField] private AudioClipEntry[] soundEntries;

        private readonly Dictionary<string, AudioClip> clipDictionary = new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);

        private void Awake()
        {
            if (audioSource == null)
            {
                if (!TryGetComponent(out audioSource))
                {
                    audioSource = gameObject.AddComponent<AudioSource>();
                }
            }

            BuildClipDictionary();
        }

        private void OnEnable()
        {
            GameEvents.SfxRequested += PlaySound;
            GameEvents.GambleStarted += OnGambleStarted;
            GameEvents.GambleAccepted += OnGambleAccepted;
            GameEvents.GambleIgnored += OnGambleIgnored;
            GameEvents.LoosenStarted += OnLoosenStarted;
            GameEvents.PlayerDied += OnPlayerDied;
            GameEvents.ZoneChanged += OnZoneChanged;

            PlayerGameplayEvents.Jumped += OnJumped;
            PlayerGameplayEvents.Landed += OnLanded;
            PlayerGameplayEvents.SodaLateTakeoff += OnSodaLateTakeoff;
            PlayerGameplayEvents.CrumbSquatStarted += OnCrumbSquatStarted;
        }

        private void OnDisable()
        {
            GameEvents.SfxRequested -= PlaySound;
            GameEvents.GambleStarted -= OnGambleStarted;
            GameEvents.GambleAccepted -= OnGambleAccepted;
            GameEvents.GambleIgnored -= OnGambleIgnored;
            GameEvents.LoosenStarted -= OnLoosenStarted;
            GameEvents.PlayerDied -= OnPlayerDied;
            GameEvents.ZoneChanged -= OnZoneChanged;

            PlayerGameplayEvents.Jumped -= OnJumped;
            PlayerGameplayEvents.Landed -= OnLanded;
            PlayerGameplayEvents.SodaLateTakeoff -= OnSodaLateTakeoff;
            PlayerGameplayEvents.CrumbSquatStarted -= OnCrumbSquatStarted;
        }

        public void PlaySound(string soundId)
        {
            if (string.IsNullOrEmpty(soundId))
            {
                return;
            }

            if (clipDictionary.TryGetValue(soundId, out AudioClip clip) && clip != null && audioSource != null)
            {
                audioSource.PlayOneShot(clip);
            }
            else
            {
                Debug.Log($"[SFXManager] Played sound: {soundId}");
            }
        }

        private void BuildClipDictionary()
        {
            clipDictionary.Clear();
            if (soundEntries == null)
            {
                return;
            }

            for (int i = 0; i < soundEntries.Length; i++)
            {
                AudioClipEntry entry = soundEntries[i];
                if (!string.IsNullOrEmpty(entry.soundId) && entry.clip != null)
                {
                    clipDictionary[entry.soundId] = entry.clip;
                }
            }
        }

        private void OnJumped() => PlaySound("jump");
        private void OnLanded() => PlaySound("land");
        private void OnSodaLateTakeoff() => PlaySound("soda_late");
        private void OnCrumbSquatStarted() => PlaySound("crumb_squat");
        private void OnZoneChanged(string zoneName) => PlaySound("zone_sting");
        private void OnGambleStarted() => PlaySound("countdown_tick");
        private void OnGambleAccepted(int multiplier) => PlaySound("countdown_accept");
        private void OnGambleIgnored() => PlaySound("countdown_ignore");
        private void OnLoosenStarted() => PlaySound("loosen_pour");
        private void OnPlayerDied(int floor, int multiplier, int score) => PlaySound("death");

        [Serializable]
        public struct AudioClipEntry
        {
            public string soundId;
            public AudioClip clip;
        }
    }
}
