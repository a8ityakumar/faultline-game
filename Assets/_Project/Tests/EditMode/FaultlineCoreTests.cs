using NUnit.Framework;
using UnityEngine;
using Faultline.Core;
using Faultline.Combat;

namespace Faultline.Tests
{
    public class FaultlineCoreTests
    {
        [Test]
        public void PaletteColors_HaveFullAlpha()
        {
            Assert.AreEqual(1f, FaultlinePalette.ConcreteVoid.a, 0.001f);
            Assert.AreEqual(1f, FaultlinePalette.ResonanceAmber.a, 0.001f);
            Assert.AreEqual(1f, FaultlinePalette.FaultCrimson.a, 0.001f);
            Assert.AreEqual(1f, FaultlinePalette.ConduitCyan.a, 0.001f);
        }

        [Test]
        public void HealthComponent_AppliesDamageAndTriggersDeath()
        {
            var go = new GameObject("TestEntity");
            var hp = go.AddComponent<HealthComponent>();
            hp.ResetHealth(100f);

            bool died = false;
            hp.OnDied += () => died = true;

            hp.ApplyDamage(new DamageInfo(60f, Vector3.zero, Vector3.zero));
            Assert.AreEqual(40f, hp.CurrentHealth, 0.01f);
            Assert.IsFalse(died);

            // Wait/bypass invulnerability check isn't needed if invuln=0.1s in edit mode (Time.time doesn't advance),
            // so verify clamping on a fresh reset with fatal damage.
            hp.ResetHealth(50f);
            hp.ApplyDamage(new DamageInfo(999f, Vector3.zero, Vector3.zero));
            Assert.AreEqual(0f, hp.CurrentHealth, 0.01f);
            Assert.IsTrue(hp.IsDead);
            Assert.IsTrue(died);

            Object.DestroyImmediate(go);
        }

        [Test]
        public void HealthComponent_HealClampsToMax()
        {
            var go = new GameObject("TestHeal");
            var hp = go.AddComponent<HealthComponent>();
            hp.ResetHealth(100f);
            hp.ApplyDamage(new DamageInfo(40f, Vector3.zero, Vector3.zero));
            hp.Heal(100f);

            Assert.AreEqual(100f, hp.CurrentHealth, 0.01f);
            Assert.AreEqual(1f, hp.Normalized, 0.001f);

            Object.DestroyImmediate(go);
        }

        [Test]
        public void AdaptivePerformanceScaler_DefaultsToFullScale()
        {
            var go = new GameObject("ScalerTest");
            var scaler = go.AddComponent<AdaptivePerformanceScaler>();
            Assert.AreEqual(1.0f, scaler.CurrentScale, 0.001f);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void GameManager_StartRunResetsCountersAndScores()
        {
            var go = new GameObject("GmTest");
            var gm = go.AddComponent<GameManager>();
            gm.StartRun();
            gm.AddScore(250);
            gm.RegisterEnemyDefeated(150);

            Assert.AreEqual(400, gm.Score);
            Assert.AreEqual(1, gm.EnemiesDefeated);
            Assert.AreEqual(GameState.Playing, gm.State);

            Object.DestroyImmediate(go);
        }

        [Test]
        public void GameManager_UnlocksGateWhenAllEnemiesDefeated()
        {
            var go = new GameObject("GmGateTest");
            var gm = go.AddComponent<GameManager>();
            bool unlocked = false;
            gm.OnGateUnlocked += () => unlocked = true;

            gm.RegisterEnemySpawned();
            gm.RegisterEnemySpawned();
            Assert.AreEqual(2, gm.RemainingEnemies);
            Assert.IsFalse(gm.GateUnlocked);

            gm.RegisterEnemyDefeated(150);
            Assert.IsFalse(gm.GateUnlocked);

            gm.RegisterEnemyDefeated(150);
            Assert.AreEqual(0, gm.RemainingEnemies);
            Assert.IsTrue(gm.GateUnlocked);
            Assert.IsTrue(unlocked);

            Object.DestroyImmediate(go);
        }
    }
}
