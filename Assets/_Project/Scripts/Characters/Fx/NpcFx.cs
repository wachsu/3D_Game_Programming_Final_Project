// Written by Claude (AI assistant).
using UnityEngine;

namespace Game.Characters.Fx
{
    /// <summary>
    /// 護送 NPC 的特效和音效：監聽自己的 FSM 換狀態 (EscortFollower.StateChanged)，播對應的粒子和聲音。
    /// EscortFollower 會自動加上這個元件，prefab 不用另外設定。
    ///
    ///   Waiting → Following       ✨ Sparkle      🔊 Accept
    ///   Distracted (小孩)          ⭐ DistractPop  🔊 KidWow
    ///   RunningToToy (小孩)        💨 RunDust      🔊 Footstep (持續)
    ///   PlayingWithToy (小孩)      🎉 Confetti
    ///   LaggingBehind (老人)       💦 Sweat        🔊 ElderHuff
    ///   Recovering (老人)          💦 Sweat + ☁ BreathPuff  🔊 ElderHuff (剛落後時已經嘆過就不再播)
    ///   Avoiding (大人)            💨 RunDust      🔊 AdultExcuse
    /// </summary>
    [RequireComponent(typeof(EscortFollower))]
    public class NpcFx : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float _volume = 0.8f;

        private EscortFollower _npc;
        private AudioSource _audio;       // 一次性的音效
        private AudioSource _loopAudio;   // 持續型的音效 (腳步聲)，離開狀態就停
        private float _loopVolume;
        private float _height = 1.6f;
        private string _previous = "";

        // 持續型的粒子：第一次用到時才建立
        private ParticleSystem _confetti, _sweat, _breath, _dust;

        private void Awake()
        {
            _npc = GetComponent<EscortFollower>();
            var cc = GetComponent<CharacterController>();
            if (cc != null)
                _height = cc.height;

            _audio = CreateSource();
            _loopAudio = CreateSource();
            _loopAudio.loop = true;
        }

        private AudioSource CreateSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            // 一半 3D：聽得出聲音從哪邊來，但鏡頭離 NPC 十幾公尺也還聽得清楚
            // (原本完全 3D、25 m 就沒聲音，鏡頭在 20 m 外時幾乎聽不到)
            source.spatialBlend = 0.5f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 6f;
            source.maxDistance = 45f;
            return source;
        }

        private void OnEnable() => EscortFollower.StateChanged += OnStateChanged;
        private void OnDisable()
        {
            EscortFollower.StateChanged -= OnStateChanged;
            StopLoopSound();
        }

        private void Update()
        {
            if (_loopAudio.clip == null)
                return;

            // 遊戲暫停時，持續型的聲音也要停；設定裡的音量改了要馬上生效
            _loopAudio.volume = _loopVolume * _volume * Game.UI.GameSettings.SfxVolume;
            if (Time.timeScale == 0f)
                _loopAudio.Pause();
            else
                _loopAudio.UnPause();
        }

        private void OnStateChanged(EscortFollower npc, string state)
        {
            if (npc != _npc)
                return;

            // 先把持續型的效果都關掉，再依新狀態打開需要的
            SetLoop(ref _confetti, false, () => NpcParticles.Confetti(transform, _height));
            SetLoop(ref _sweat, false, () => NpcParticles.Sweat(transform, _height));
            SetLoop(ref _breath, false, () => NpcParticles.BreathPuff(transform, _height));
            SetLoop(ref _dust, false, () => NpcParticles.RunDust(transform));

            StopLoopSound();

            switch (state)
            {
                case "Following":
                    if (_previous == "Waiting")
                    {
                        PlayOnce(NpcParticles.Sparkle(transform, _height));
                        Play(NpcAudio.Accept(), 1f);
                    }
                    break;

                case "Distracted":
                    PlayOnce(NpcParticles.DistractPop(transform, _height));
                    Play(NpcAudio.KidWow(), 1f);
                    break;

                case "RunningToToy":
                    SetLoop(ref _dust, true, () => NpcParticles.RunDust(transform));
                    PlayLoop(NpcAudio.Footstep(), 0.5f);
                    break;

                case "PlayingWithToy":
                    SetLoop(ref _confetti, true, () => NpcParticles.Confetti(transform, _height));
                    break;

                case "LaggingBehind":
                    SetLoop(ref _sweat, true, () => NpcParticles.Sweat(transform, _height));
                    Play(NpcAudio.ElderHuff(), 0.9f);
                    break;

                case "Recovering":
                    SetLoop(ref _sweat, true, () => NpcParticles.Sweat(transform, _height));
                    SetLoop(ref _breath, true, () => NpcParticles.BreathPuff(transform, _height));
                    if (_previous != "LaggingBehind")   // 落後時已經嘆過氣了，同一次休息只嘆一次
                        Play(NpcAudio.ElderHuff(), 0.9f);
                    break;

                case "Avoiding":
                    SetLoop(ref _dust, true, () => NpcParticles.RunDust(transform));
                    Play(NpcAudio.AdultExcuse(), 1f);
                    break;
            }
            _previous = state;
        }

        // 測試用：Play 時在 Inspector 對 NpcFx 按右鍵 → Test Sounds，依序播全部音效
        [ContextMenu("Test Sounds")]
        private void TestSounds()
        {
            if (!Application.isPlaying)
            {
                Debug.Log("[NpcFx] 請在 Play 模式下測試");
                return;
            }
            Debug.Log($"[NpcFx] 測試音效：AudioListener.volume = {AudioListener.volume}, AudioListener.pause = {AudioListener.pause}, " +
                      $"離鏡頭 {(Camera.main != null ? Vector3.Distance(Camera.main.transform.position, transform.position).ToString("0.0") : "?")} m");
            StartCoroutine(TestRoutine());
        }

        private System.Collections.IEnumerator TestRoutine()
        {
            foreach (AudioClip clip in new[] { NpcAudio.Accept(), NpcAudio.KidWow(), NpcAudio.ElderHuff(), NpcAudio.AdultExcuse(), NpcAudio.Footstep() })
            {
                Play(clip, 1f);
                yield return new WaitForSeconds(clip.length + 0.3f);
            }
        }

        private void Play(AudioClip clip, float volume, float pitch = 1f)
        {
            _audio.pitch = pitch;
            _audio.PlayOneShot(clip, volume * _volume * Game.UI.GameSettings.SfxVolume);
        }

        private void PlayLoop(AudioClip clip, float volume, float pitch = 1f)
        {
            _loopVolume = volume;
            _loopAudio.clip = clip;
            _loopAudio.pitch = pitch;
            _loopAudio.volume = volume * _volume * Game.UI.GameSettings.SfxVolume;
            _loopAudio.Play();
        }

        private void StopLoopSound()
        {
            if (_loopAudio == null)
                return;   // 換場景時 AudioSource 可能先被刪掉
            _loopAudio.Stop();
            _loopAudio.clip = null;
        }

        // 一次性的粒子：播完自己刪掉
        private static void PlayOnce(ParticleSystem ps)
        {
            ps.Play();
            Destroy(ps.gameObject, 2f);
        }

        private static void SetLoop(ref ParticleSystem ps, bool on, System.Func<ParticleSystem> create)
        {
            if (on)
            {
                if (ps == null)
                    ps = create();
                if (!ps.isPlaying)
                    ps.Play();
            }
            else if (ps != null && ps.isPlaying)
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);   // 已經噴出去的讓它自然消失
            }
        }
    }
}
