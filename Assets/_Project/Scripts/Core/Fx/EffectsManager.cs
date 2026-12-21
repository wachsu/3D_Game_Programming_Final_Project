using System.Collections;
using UnityEngine;

namespace Game.Core.Fx
{
    /// <summary>
    /// 4.D.3 全域特效：只監聽 GameEvents，NPC 成功送達廁所 (RescueCompleted) 時
    /// 在 NPC 位置放閃光粒子，並播開門音效與成功提示音。
    /// 放在 Main scene 的 GameManager 旁即可，不需要任何其他元件的參考。
    /// </summary>
    public class EffectsManager : MonoBehaviour
    {
        public static EffectsManager Instance { get; private set; }

        [Header("Optional overrides (empty = procedural)")]
        [SerializeField] private AudioClip _doorOpenClip;
        [SerializeField] private AudioClip _chimeClip;
        [SerializeField] private Material _particleMaterial;

        [Header("Settings")]
        [SerializeField, Range(0f, 1f)] private float _volume = 0.8f;
        [SerializeField] private float _flashHeightOffset = 0.2f;
        [SerializeField] private float _chimeDelay = 0.35f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            if (_doorOpenClip == null) _doorOpenClip = ProceduralAudio.DoorOpen();
            if (_chimeClip == null) _chimeClip = ProceduralAudio.Chime();
        }

        private void OnEnable() => GameEvents.RescueCompleted += OnRescueCompleted;
        private void OnDisable() => GameEvents.RescueCompleted -= OnRescueCompleted;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnRescueCompleted(IRescueTarget target)
        {
            if (target == null || target.Transform == null) return;
            PlayRestroomFound(target.Transform.position);
        }

        /// <summary>找到廁所：閃光粒子 + 開門音效，稍後接成功提示音。</summary>
        public void PlayRestroomFound(Vector3 position)
        {
            ParticleFactory.CreateFlash(position + Vector3.up * _flashHeightOffset, _particleMaterial).Play();
            AudioSource.PlayClipAtPoint(_doorOpenClip, position, _volume * Game.UI.GameSettings.SfxVolume);
            StartCoroutine(DelayedChime(position));
        }

        private IEnumerator DelayedChime(Vector3 position)
        {
            yield return new WaitForSeconds(_chimeDelay);
            AudioSource.PlayClipAtPoint(_chimeClip, position, _volume * Game.UI.GameSettings.SfxVolume);
        }
    }
}
