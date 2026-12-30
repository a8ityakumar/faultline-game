using UnityEngine;
using Faultline.Core;

namespace Faultline.World
{
    /// <summary>
    /// Animates the Level 3 abyssal water plane below the parkour track with gentle
    /// UV scrolling and vertical swell. If the player falls in, triggers a cyan splash
    /// and cleanly respawns them on the parkour starting pad.
    /// </summary>
    public class WaterSurfaceAnimator : MonoBehaviour
    {
        [SerializeField] private Vector2 scrollSpeed = new Vector2(0.18f, 0.11f);
        [SerializeField] private float swellAmplitude = 0.08f;
        [SerializeField] private float swellFrequency = 1.2f;
        [SerializeField] private Vector3 respawnPosition = new Vector3(0f, 1.5f, 0f);

        private Renderer _renderer;
        private Material _runtimeMat;
        private Vector2 _offset;
        private Vector3 _basePos;
        private Transform _player;
        private CharacterController _playerCc;
        private float _respawnCooldown;

        private void Awake()
        {
            _renderer = GetComponent<Renderer>();
            if (_renderer != null) _runtimeMat = _renderer.material;
            _basePos = transform.position;
        }

        private void Start()
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null)
            {
                _player = p.transform;
                _playerCc = p.GetComponent<CharacterController>();
            }
        }

        private void Update()
        {
            // Scroll UV ripples
            if (_runtimeMat != null)
            {
                _offset += scrollSpeed * Time.deltaTime;
                if (_runtimeMat.HasProperty("_BaseMap")) _runtimeMat.SetTextureOffset("_BaseMap", _offset);
                if (_runtimeMat.HasProperty("_MainTex")) _runtimeMat.SetTextureOffset("_MainTex", _offset);
                if (_runtimeMat.HasProperty("_BumpMap")) _runtimeMat.SetTextureOffset("_BumpMap", _offset * 0.85f);
                if (_runtimeMat.HasProperty("_SpecGlossMap")) _runtimeMat.SetTextureOffset("_SpecGlossMap", _offset * 1.15f);
            }

            // Gentle vertical tide swell
            float dy = Mathf.Sin(Time.time * swellFrequency) * swellAmplitude;
            transform.position = _basePos + Vector3.up * dy;

            // Respawn player cleanly if they fall off the parkour track into the water
            _respawnCooldown = Mathf.Max(0f, _respawnCooldown - Time.deltaTime);
            if (_player != null && _respawnCooldown <= 0f && _player.position.y < _basePos.y + 0.5f)
            {
                _respawnCooldown = 0.75f;
                VfxBurstSystem.Instance?.SpawnShockwave(new Vector3(_player.position.x, _basePos.y + 0.1f, _player.position.z), FaultlinePalette.ConduitCyan, 5.5f, 0.45f);
                ProceduralAudio.Instance?.PlayJump();
                if (_playerCc != null) _playerCc.enabled = false;
                _player.position = respawnPosition;
                if (_playerCc != null) _playerCc.enabled = true;
            }
        }
    }
}
