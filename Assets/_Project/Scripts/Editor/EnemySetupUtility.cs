using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnderTheRain.Combat;
using UnderTheRain.Enemies;
using UnderTheRain.Visuals;
using UnderTheRain.World;

namespace UnderTheRain.Editor
{
    /// <summary>
    /// Shared scaffolding for combat-ready enemies used by the zone setup menus.
    /// Supports both legacy 2D placeholder visuals and 2.5D lit pixel-art sprites with
    /// alpha-cutout shadows, inverse-scale 1:1 32-PPU pixel perfection, and HDR state-reactive sensor eyes.
    /// </summary>
    internal static class EnemySetupUtility
    {
        private const string PartsPickupPrefabPath = "Assets/_Project/Prefabs/Environment/PartsPickup.prefab";

        public enum RobotArchetype
        {
            Scout,
            Worker,
            Drone
        }

        public static void EnsureCombatLayers()
        {
            CombatTestRoomSetup.EnsureLayer("PlayerHitbox");
            CombatTestRoomSetup.EnsureLayer("PlayerHurtbox");
            CombatTestRoomSetup.EnsureLayer("EnemyHitbox");
            CombatTestRoomSetup.EnsureLayer("EnemyHurtbox");
            CombatTestRoomSetup.ConfigureCombatCollisionMatrix();
        }

        public struct RobotSpec
        {
            public RobotArchetype archetype;
            public int health;
            public float patrolSpeed;
            public float patrolHalfWidth;
            public Color color;
            public Vector2 scale;
            public int partsDrop;
            public bool startDormant;
            public float wakeRadius;
            public float chaseSpeed;
            public float viewRange;
            public bool flying;

            public RobotSpec AsDormant(float radius)
            {
                var copy = this;
                copy.startDormant = true;
                copy.wakeRadius = radius;
                return copy;
            }
        }

        public static readonly RobotSpec Scout = new RobotSpec
        {
            archetype = RobotArchetype.Scout,
            health = 4, patrolSpeed = 2.2f, patrolHalfWidth = 2.0f,
            color = new Color(0.45f, 0.75f, 0.95f, 1f), scale = new Vector2(1.0f, 1.7f), partsDrop = 10,
            chaseSpeed = 4.4f, viewRange = 9f
        };

        public static readonly RobotSpec Worker = new RobotSpec
        {
            archetype = RobotArchetype.Worker,
            health = 6, patrolSpeed = 1.2f, patrolHalfWidth = 2.5f,
            color = new Color(0.82f, 0.56f, 0.30f, 1f), scale = new Vector2(1.4f, 1.9f), partsDrop = 15,
            chaseSpeed = 2.6f, viewRange = 7.5f
        };

        public static readonly RobotSpec DormantScout = new RobotSpec
        {
            archetype = RobotArchetype.Scout,
            health = 2, patrolSpeed = 0.5f, patrolHalfWidth = 0.2f,
            color = new Color(0.33f, 0.45f, 0.55f, 1f), scale = new Vector2(1.0f, 1.5f), partsDrop = 10,
            startDormant = true, wakeRadius = 0f, chaseSpeed = 4.4f, viewRange = 9f
        };

        public static readonly RobotSpec Drone = new RobotSpec
        {
            archetype = RobotArchetype.Drone,
            health = 2, patrolSpeed = 1.8f, patrolHalfWidth = 3.0f,
            color = new Color(0.72f, 0.52f, 0.92f, 1f), scale = new Vector2(1.0f, 0.7f), partsDrop = 5,
            chaseSpeed = 4.5f, viewRange = 10f, flying = true
        };

        public static GameObject CreateScoutRobot(string name, Transform parent, Sprite sprite, Vector2 feetPos, CharacterPixelArtGenerator.CharacterSet art25D = null)
            => CreateRobot(name, parent, sprite, feetPos, Scout, art25D);

        public static GameObject CreateWorkerRobot(string name, Transform parent, Sprite sprite, Vector2 feetPos, CharacterPixelArtGenerator.CharacterSet art25D = null)
            => CreateRobot(name, parent, sprite, feetPos, Worker, art25D);

        public static GameObject CreateDormantScout(string name, Transform parent, Sprite sprite, Vector2 feetPos, CharacterPixelArtGenerator.CharacterSet art25D = null)
            => CreateRobot(name, parent, sprite, feetPos, DormantScout, art25D);

        public static GameObject CreateDrone(string name, Transform parent, Sprite sprite, Vector2 hoverPos, CharacterPixelArtGenerator.CharacterSet art25D = null)
            => CreateRobot(name, parent, sprite, hoverPos, Drone, art25D);

        public static GameObject CreateRobot(
            string name,
            Transform parent,
            Sprite sprite,
            Vector2 position,
            RobotSpec spec,
            CharacterPixelArtGenerator.CharacterSet art25D = null)
        {
            Vector2 worldPos = spec.flying ? position : position + new Vector2(0f, spec.scale.y * 0.5f);
            int groundLayer = LayerMask.NameToLayer("Ground");
            int oneWayLayer = LayerMask.NameToLayer("OneWayPlatform");
            int solidMask = groundLayer >= 0 ? 1 << groundLayer : 0;
            int floorMask = solidMask | (oneWayLayer >= 0 ? 1 << oneWayLayer : 0);

            int eHit = LayerMask.NameToLayer("EnemyHitbox");
            int eHurt = LayerMask.NameToLayer("EnemyHurtbox");

            var robotGo = new GameObject(name);
            robotGo.transform.SetParent(parent, false);
            robotGo.transform.position = worldPos;
            robotGo.transform.localScale = new Vector3(spec.scale.x, spec.scale.y, 1f);

            var rootSr = robotGo.AddComponent<SpriteRenderer>();
            rootSr.sprite = sprite;
            rootSr.color = spec.color;
            // In 2.5D mode, hide the stretched placeholder square and drive an unstretched 32-PPU child visual instead!
            if (art25D != null)
            {
                rootSr.enabled = false;
            }

            var rb = robotGo.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;

            var health = robotGo.AddComponent<HealthComponent>();
            var healthSo = new SerializedObject(health);
            healthSo.FindProperty("maxHealth").intValue = spec.health;
            healthSo.FindProperty("invulnerabilityDuration").floatValue = 0.1f;
            healthSo.ApplyModifiedPropertiesWithoutUndo();

            var glyphGo = new GameObject("AlertGlyph");
            glyphGo.transform.SetParent(robotGo.transform, false);
            glyphGo.transform.localPosition = new Vector3(0f, 0.5f + 0.35f / spec.scale.y, -0.08f);
            glyphGo.transform.localScale = new Vector3(0.16f / spec.scale.x, 0.42f / spec.scale.y, 1f);
            var glyphSr = glyphGo.AddComponent<SpriteRenderer>();
            glyphSr.sprite = sprite;
            glyphSr.color = new Color(1f, 0.32f, 0.22f, 1f);
            glyphSr.sortingOrder = 8;
            glyphSr.enabled = false;

            var awareness = robotGo.AddComponent<EnemyAwareness>();
            var awarenessSo = new SerializedObject(awareness);
            awarenessSo.FindProperty("viewRange").floatValue = spec.viewRange > 0f ? spec.viewRange : 9f;
            awarenessSo.FindProperty("sightBlockers").intValue = solidMask;
            awarenessSo.FindProperty("alertGlyph").objectReferenceValue = glyphSr;
            awarenessSo.ApplyModifiedPropertiesWithoutUndo();

            var patrol = robotGo.AddComponent<PatrolInterferenceTarget>();
            var patrolSo = new SerializedObject(patrol);
            patrolSo.FindProperty("chaseSpeed").floatValue = spec.chaseSpeed > 0f ? spec.chaseSpeed : 4f;
            patrolSo.FindProperty("obstacleMask").intValue = solidMask;
            patrolSo.FindProperty("floorMask").intValue = floorMask;
            patrolSo.FindProperty("faction").enumValueIndex = (int)EnemyFaction.CollectiveMachine;
            patrolSo.FindProperty("bodyRenderer").objectReferenceValue = rootSr;
            patrolSo.FindProperty("patrolSpeed").floatValue = spec.patrolSpeed;
            patrolSo.FindProperty("patrolHalfWidth").floatValue = spec.patrolHalfWidth;
            patrolSo.FindProperty("startDormant").boolValue = spec.startDormant;
            patrolSo.FindProperty("wakeRadius").floatValue = spec.wakeRadius;
            patrolSo.ApplyModifiedPropertiesWithoutUndo();

            if (spec.flying)
            {
                var motor = robotGo.AddComponent<FlyingDroneMotor>();
                var motorSo = new SerializedObject(motor);
                motorSo.FindProperty("hoverSpeed").floatValue = spec.patrolSpeed;
                motorSo.FindProperty("hoverHalfWidth").floatValue = spec.patrolHalfWidth;
                motorSo.FindProperty("chaseSpeed").floatValue = spec.chaseSpeed > 0f ? spec.chaseSpeed : 4.5f;
                motorSo.FindProperty("obstacleMask").intValue = solidMask;
                motorSo.ApplyModifiedPropertiesWithoutUndo();
            }

            var hurtGo = new GameObject("EnemyHurtbox") { layer = eHurt };
            hurtGo.transform.SetParent(robotGo.transform, false);
            var hurtCol = hurtGo.AddComponent<BoxCollider2D>();
            hurtCol.isTrigger = true;
            hurtCol.size = Vector2.one;
            var hurtbox = hurtGo.AddComponent<Hurtbox>();
            var hurtSo = new SerializedObject(hurtbox);
            hurtSo.FindProperty("damageableTarget").objectReferenceValue = health;
            hurtSo.ApplyModifiedPropertiesWithoutUndo();

            var hitGo = new GameObject("ContactHitbox") { layer = eHit };
            hitGo.transform.SetParent(robotGo.transform, false);
            var hitCol = hitGo.AddComponent<BoxCollider2D>();
            hitCol.isTrigger = true;
            hitCol.size = new Vector2(0.85f, 0.9f);
            var hitbox = hitGo.AddComponent<Hitbox>();
            var hitSo = new SerializedObject(hitbox);
            hitSo.FindProperty("alwaysActive").boolValue = true;
            hitSo.ApplyModifiedPropertiesWithoutUndo();

            var enemy = robotGo.AddComponent<ScoutRobotEnemy>();
            var enemySo = new SerializedObject(enemy);
            enemySo.FindProperty("bodyRenderer").objectReferenceValue = rootSr;
            enemySo.FindProperty("contactHitbox").objectReferenceValue = hitGo;
            enemySo.FindProperty("partsDropAmount").intValue = spec.partsDrop;
            enemySo.FindProperty("partsPickupPrefab").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<PartsPickup>(PartsPickupPrefabPath);
            enemySo.ApplyModifiedPropertiesWithoutUndo();

            // ── Attach 2.5D Lit Pixel Sprite + HDR Sensor Eye + 3D Sensor Light ──
            if (art25D != null)
            {
                Attach25DRobotVisuals(robotGo, spec, art25D);
            }

            return robotGo;
        }

        private static void Attach25DRobotVisuals(GameObject robotGo, RobotSpec spec, CharacterPixelArtGenerator.CharacterSet art)
        {
            // Cancel parent collider scaling so 32-PPU pixel art stays strictly 1:1 unstretched!
            var visualRoot = new GameObject("Visual25D");
            visualRoot.transform.SetParent(robotGo.transform, false);
            visualRoot.transform.localScale = new Vector3(1f / spec.scale.x, 1f / spec.scale.y, 1f);
            visualRoot.transform.localPosition = new Vector3(0f, spec.flying ? 0f : 0.04f, -0.04f);

            Sprite[] idle = spec.archetype == RobotArchetype.Worker ? art.WorkerIdle
                : spec.archetype == RobotArchetype.Drone ? art.DroneMove
                : art.ScoutIdle;
            Sprite[] move = spec.archetype == RobotArchetype.Worker ? art.WorkerMove
                : spec.archetype == RobotArchetype.Drone ? art.DroneMove
                : art.ScoutMove;
            Sprite[] sensor = spec.archetype == RobotArchetype.Worker ? art.WorkerSensor
                : spec.archetype == RobotArchetype.Drone ? art.DroneSensor
                : art.ScoutSensor;

            var bodyGo = new GameObject("LitBodySprite");
            bodyGo.transform.SetParent(visualRoot.transform, false);
            var bodySr = bodyGo.AddComponent<SpriteRenderer>();
            bodySr.sprite = idle != null && idle.Length > 0 ? idle[0] : null;
            bodySr.sharedMaterial = art.LitMaterial;
            bodySr.shadowCastingMode = ShadowCastingMode.On;
            bodySr.receiveShadows = true;
            bodySr.sortingOrder = 2;

            var sensorGo = new GameObject("SensorEyeHDR");
            sensorGo.transform.SetParent(visualRoot.transform, false);
            sensorGo.transform.localPosition = new Vector3(0f, 0f, -0.01f);
            var sensorSr = sensorGo.AddComponent<SpriteRenderer>();
            sensorSr.sprite = sensor != null && sensor.Length > 0 ? sensor[0] : null;
            sensorSr.sharedMaterial = art.UnlitEmissiveMaterial;
            sensorSr.sortingOrder = 3;

            var lightGo = new GameObject("SensorPointLight3D");
            lightGo.transform.SetParent(visualRoot.transform, false);
            lightGo.transform.localPosition = new Vector3(0.25f, spec.flying ? 0f : 0.45f, -0.35f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 3.2f;
            light.intensity = 1.0f;
            light.shadows = LightShadows.None;

            var anim = robotGo.AddComponent<RobotVisualAnimator>();
            var animSo = new SerializedObject(anim);
            animSo.FindProperty("bodyRenderer").objectReferenceValue = bodySr;
            animSo.FindProperty("sensorEmissionRenderer").objectReferenceValue = sensorSr;
            animSo.FindProperty("sensorLight").objectReferenceValue = light;
            AssignSpriteArray(animSo.FindProperty("idleFrames"), idle);
            AssignSpriteArray(animSo.FindProperty("moveFrames"), move);
            AssignSpriteArray(animSo.FindProperty("sensorFrames"), sensor);
            animSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignSpriteArray(SerializedProperty prop, Sprite[] sprites)
        {
            if (prop == null || sprites == null) return;
            prop.arraySize = sprites.Length;
            for (int i = 0; i < sprites.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
            }
        }
    }
}
