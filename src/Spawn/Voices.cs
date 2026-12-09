// Fronts & Rivals: natural GTA V ambient voices on freemode guards and rival crew members (pure rules in Data.VoiceRules).
// Freemode peds (mp_m/f_freemode_01) are mute by default; assigning a verified GTA V ambient voice bank lets the game's
// own audio engine voice them in combat and lets us play natural contextual greetings, warnings and fight shouts.
// Standard ambient NPC models keep their own built-in game voice.
using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using FrontsAndRivals.Core;
using FrontsAndRivals.Data;

namespace FrontsAndRivals.Spawn
{
    public static class Voices
    {
        private static readonly Dictionary<int, string> _voiceByHandle = new Dictionary<int, string>();
        private static readonly Dictionary<int, int> _lastByHandle = new Dictionary<int, int>();
        private static int _lastGlobal;
        private static bool _hasGlobal;

        /// <summary>Assigns a GTA V ambient voice bank to a dressed freemode ped so it speaks naturally in combat and barks.</summary>
        public static void Assign(Ped ped, string voice)
        {
            if (ped == null || !ped.Exists() || string.IsNullOrEmpty(voice)) return;
            int h = ped.Handle;
            string current;
            if (_voiceByHandle.TryGetValue(h, out current) && current == voice) return;
            try
            {
                ped.Voice = voice;
                _voiceByHandle[h] = voice;
            }
            catch (Exception ex) { Log.Error("Voices.Assign", ex); }
        }

        /// <summary>Plays a contextual ambient line on a ped (respecting global and per-ped cooldowns).
        /// Uses the assigned voice on freemode peds, or the NPC's own native voice on standard models.</summary>
        public static bool Say(Ped ped, Bark bark, bool shouted = false, int pedCooldownMs = VoiceRules.PedCooldownMs)
        {
            if (ped == null || !ped.Exists() || ped.IsDead) return false;
            try
            {
                if (ped.IsAnySpeechPlaying) return false;
                int now = Game.GameTime;
                int h = ped.Handle;
                int lastPed;
                bool hasPed = _lastByHandle.TryGetValue(h, out lastPed);
                if (!VoiceRules.CanSpeak(now, lastPed, hasPed, _lastGlobal, _hasGlobal, pedCooldownMs, VoiceRules.GlobalGapMs))
                    return false;

                string speech = VoiceRules.SpeechName(bark);
                SpeechModifier mod = shouted ? SpeechModifier.ForceShouted : SpeechModifier.ForceNormal;
                string voice;
                if (_voiceByHandle.TryGetValue(h, out voice) && !string.IsNullOrEmpty(voice))
                    ped.PlayAmbientSpeech(speech, voice, mod);
                else
                    ped.PlayAmbientSpeech(speech, mod);

                _lastByHandle[h] = now;
                _lastGlobal = now;
                _hasGlobal = true;
                return true;
            }
            catch (Exception ex)
            {
                Log.Error("Voices.Say", ex);
                return false;
            }
        }

        /// <summary>Has the closest living ped in the list speak (useful for a group warning or shout without overlap).</summary>
        public static bool SayNearest(IEnumerable<Ped> peds, Vector3 to, Bark bark, bool shouted = false, float maxRange = 45f)
        {
            if (peds == null) return false;
            Ped best = null;
            float bestD = maxRange;
            foreach (Ped p in peds)
            {
                if (p == null || !p.Exists() || p.IsDead) continue;
                float d = p.Position.DistanceTo(to);
                if (d < bestD) { bestD = d; best = p; }
            }
            return best != null && Say(best, bark, shouted);
        }

        /// <summary>Clears cached ped handles and cooldowns when the world is cleared or reset.</summary>
        public static void Clear()
        {
            _voiceByHandle.Clear();
            _lastByHandle.Clear();
            _hasGlobal = false;
            _lastGlobal = 0;
        }
    }
}
