using UnityEngine;
using Faultline.Core;
using Faultline.Combat;
using Faultline.AI;

namespace Faultline.World
{
    /// <summary>
    /// Spawns escalating waves of Sentinel Drones and Rift Stalkers whenever a Fault Anchor
    /// is stabilized, creating dying-light/control style combat tension around objectives.
    /// </summary>
    public class EnemyWaveSpawner : MonoBehaviour
    {
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField] private int dronesPerWave = 1;
        [SerializeField] private int stalkersPerWave = 1;

        private int _lastAnchorCount;

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnAnchorsChanged += HandleAnchorsChanged;
            }
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnAnchorsChanged -= HandleAnchorsChanged;
            }
        }

        private void HandleAnchorsChanged(int current, int required)
        {
            if (current <= _lastAnchorCount || current >= required)
            {
                _lastAnchorCount = current;
                return;
            }
            _lastAnchorCount = current;
            SpawnEscalationWave(current);
        }

        public void SpawnEscalationWave(int waveNumber)
        {
            int droneCount = dronesPerWave + (waveNumber - 1);
            int stalkerCount = stalkersPerWave + Mathf.Max(0, waveNumber - 1);

            for (int i = 0; i < droneCount; i++)
            {
                Vector3 pos = GetSpawnPosition(i) + Vector3.up * 4.2f;
                GameObject drone = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                drone.name = $"Wave{waveNumber}_Sentinel_Drone_{i + 1}";
                drone.transform.position = pos;
                drone.AddComponent<HealthComponent>();
                drone.AddComponent<SentinelDroneAI>();
                ApplyColor(drone, FaultlinePalette.FaultCrimson);
            }

            for (int i = 0; i < stalkerCount; i++)
            {
                Vector3 pos = GetSpawnPosition(i + droneCount) + Vector3.up * 1.1f;
                GameObject stalker = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                stalker.name = $"Wave{waveNumber}_Rift_Stalker_{i + 1}";
                stalker.transform.position = pos;
                stalker.AddComponent<HealthComponent>();
                stalker.AddComponent<RiftStalkerAI>();
                ApplyColor(stalker, FaultlinePalette.FaultCrimson);
            }
        }

        private Vector3 GetSpawnPosition(int index)
        {
            if (spawnPoints != null && spawnPoints.Length > 0)
            {
                return spawnPoints[index % spawnPoints.Length].position;
            }
            float angle = (index * 1.35f) * Mathf.PI;
            return new Vector3(Mathf.Cos(angle) * 20f, 0f, Mathf.Sin(angle) * 20f);
        }

        private static void ApplyColor(GameObject go, Color color)
        {
            var r = go.GetComponent<MeshRenderer>();
            if (r == null) return;
            Shader shader = Shader.Find("Universal Render Pipeline/Simple Lit")
                            ?? Shader.Find("Universal Render Pipeline/Unlit")
                            ?? Shader.Find("Standard");
            r.sharedMaterial = new Material(shader) { color = color };
        }
    }
}
