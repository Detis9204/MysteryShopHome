using System.Collections.Generic;
using MysteryShop.Definitions;
using UnityEngine;

// 소리 자리(2026-11-28, docs/08-ui.md 5-3): 음악·계절 환경음·효과음을 소리 이름으로 튼다.
// 파일은 Resources/<folder>/<파일 이름>에서 찾고, 없으면 조용히 넘어간다(실제 소리 파일은 나중에).
namespace MysteryShop.Presentation
{
    public class SoundPlayer : MonoBehaviour
    {
        AudioSource music, ambience, effects;
        string musicCue, ambienceCue;
        SoundBalance balance;
        readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

        public float MusicVolume = 0.7f;     // 0~1. 계절 환경음도 이 음량을 따른다
        public float EffectsVolume = 0.8f;

        public void Init(SoundBalance sound)
        {
            balance = sound;
            music = Make(true);
            ambience = Make(true);
            effects = Make(false);
        }

        AudioSource Make(bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.loop = loop;
            source.playOnAwake = false;
            return source;
        }

        // 소리 이름 → 파일 이름으로 찾는다. 없으면 null(한 번 찾은 결과는 기억)
        AudioClip Clip(string cue)
        {
            if (balance == null || string.IsNullOrEmpty(cue) || !balance.Cues.TryGetValue(cue, out var file)) return null;
            if (!cache.TryGetValue(file, out var clip))
            {
                clip = Resources.Load<AudioClip>(balance.Folder + "/" + file);
                cache[file] = clip;
            }
            return clip;
        }

        public void SetMusic(string cue) => Switch(music, ref musicCue, cue);
        public void SetAmbience(string cue) => Switch(ambience, ref ambienceCue, cue);

        void Switch(AudioSource source, ref string current, string cue)
        {
            if (source == null || cue == current) return;
            current = cue;
            var clip = Clip(cue);
            if (clip == null)
            {
                source.Stop();
                source.clip = null;
                return;
            }
            source.clip = clip;
            source.Play();
        }

        public void Play(string cue)
        {
            var clip = Clip(cue);
            if (clip != null && effects != null) effects.PlayOneShot(clip, EffectsVolume);
        }

        void Update()
        {
            if (music == null) return;
            music.volume = MusicVolume;
            ambience.volume = MusicVolume;
        }
    }
}
