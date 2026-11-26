using System;
using System.Collections;
using UnityEngine;

namespace SanBuQi.Presentation
{
    // 反馈音在启动时合成，等正式音效到位后换成资源。
    public sealed class FeedbackPlayer : MonoBehaviour
    {
        private AudioSource source;
        private AudioClip collect;
        private AudioClip bonus;
        private AudioClip damage;
        private AudioClip settle;
        private AudioClip refuse;

        public void Initialize()
        {
            source = gameObject.AddComponent<AudioSource>();
            collect = Tone(660, .09f); bonus = Tone(990, .14f); damage = Tone(95, .13f);
            settle = Tone(440, .2f); refuse = Tone(180, .06f);
        }

        public void Collect(float volume, bool withBonus) => source.PlayOneShot(withBonus ? bonus : collect, volume * .3f);
        public void Settle(float volume) => source.PlayOneShot(settle, volume * .3f);
        public void Refuse(float volume) => source.PlayOneShot(refuse, volume * .25f);

        // 扣血：低音一声，棋盘横抖，画面红闪。强度由设置里的「震动与红闪」决定。
        public IEnumerator Damage(float volume, float intensity, Action<float> flash, Action<float> shake)
        {
            source.PlayOneShot(damage, volume * .35f);
            for (float elapsed = 0; elapsed < .16f; elapsed += Time.unscaledDeltaTime)
            {
                float fade = 1 - elapsed / .16f;
                shake(Mathf.Sin(elapsed * 140) * .14f * intensity * fade);
                flash(.30f * intensity * fade);
                yield return null;
            }
            shake(0); flash(0);
        }

        private static AudioClip Tone(float frequency, float seconds)
        {
            int count = Mathf.CeilToInt(44100 * seconds);
            float[] samples = new float[count];
            for (int i = 0; i < count; i++)
                samples[i] = Mathf.Sin(2 * Mathf.PI * frequency * i / 44100) * Mathf.Sin(Mathf.PI * i / count) * .4f;
            AudioClip clip = AudioClip.Create("Feedback", count, 1, 44100, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void OnDestroy()
        {
            Destroy(collect); Destroy(bonus); Destroy(damage); Destroy(settle); Destroy(refuse);
        }
    }
}
