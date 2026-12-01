using UnityEngine;

namespace BlazeRoyale
{
    public class BRGameManager : MonoBehaviour
    {
        public static BRGameManager Instance { get; private set; }

        public GameState CurrentState { get; private set; } = GameState.Lobby;
        public int AliveCount { get; private set; } = 20;
        public int PlayerKills { get; private set; }
        public float TotalPlayerDamage { get; set; }

        private BRIslandGenerator _island;
        private BRSafeZone _safeZone;
        private BRPlayerController _player;
        private float _matchStartTime;
        private bool _airdropSpawned;

        private static readonly string[] BotNames =
        {
            "Shadow_IN", "ViperX", "BlazeKing", "Nova_OP", "SniperRaj",
            "Ghost_99", "ApexWarrior", "CobraFF", "TitanBoy", "Aryan_YT",
            "RogueWolf", "VenomStrike", "StormKiller", "ReaperX", "Zoro_BR",
            "KiraPro", "FuryShot", "Ninja_07", "ClutchGod"
        };

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (BRAudioSynth.Instance == null)
                gameObject.AddComponent<BRAudioSynth>();

            _island = gameObject.AddComponent<BRIslandGenerator>();
            _safeZone = gameObject.AddComponent<BRSafeZone>();
            gameObject.AddComponent<BRMobileHUD>();
        }

        private void Start()
        {
            _island.BuildIsland();
            float lobbyY = BRIslandGenerator.GetTerrainHeight(0f, -12f) + 0.1f;
            SpawnOrResetPlayer(new Vector3(0f, lobbyY, -12f));
            CurrentState = GameState.Lobby;
            if (BRMobileHUD.Instance != null)
                BRMobileHUD.Instance.SetScreenMode(GameState.Lobby);
        }

        public void StartMatch()
        {
            ClearOldEntities();
            _island.BuildIsland();
            _safeZone.ResetZone();

            PlayerKills = 0;
            TotalPlayerDamage = 0f;
            AliveCount = 20;
            _matchStartTime = Time.time;
            _airdropSpawned = false;

            Vector3 dropPos = new Vector3(Random.Range(-20f, 20f), 64f, Random.Range(-20f, 20f));
            SpawnOrResetPlayer(dropPos);
            _player.BeginMatchDrop(dropPos);

            SpawnBots(19);

            CurrentState = GameState.ParachuteDrop;
            if (BRMobileHUD.Instance != null)
            {
                BRMobileHUD.Instance.SetScreenMode(GameState.ParachuteDrop);
                BRMobileHUD.Instance.ShowAnnouncement("SKYDIVE! LAND & SURVIVE!", new Color(1f, 0.82f, 0.15f));
            }
        }

        public void OnPlayerLanded()
        {
            if (CurrentState == GameState.ParachuteDrop)
            {
                CurrentState = GameState.Playing;
                if (BRMobileHUD.Instance != null)
                    BRMobileHUD.Instance.ShowAnnouncement("BATTLE STARTED! FIND WEAPONS & JEEPS!", new Color(1f, 0.45f, 0.12f));
            }
        }

        public void RegisterElimination(string killer, string victim, string weapon, bool headshot)
        {
            AliveCount = Mathf.Max(1, AliveCount - 1);
            if (_player != null && killer == _player.playerName)
                PlayerKills++;

            if (BRMobileHUD.Instance != null)
                BRMobileHUD.Instance.AddKillFeed(killer, victim, headshot);

            if (CurrentState == GameState.Playing && AliveCount <= 1 && _player != null && _player.IsAlive)
            {
                CurrentState = GameState.Victory;
                if (BRAudioSynth.Instance != null) BRAudioSynth.Instance.PlayBooyah();
                if (BRMobileHUD.Instance != null)
                    BRMobileHUD.Instance.ShowEndStats(true, 1, PlayerKills, TotalPlayerDamage, Time.time - _matchStartTime);
            }
        }

        public void OnPlayerDied(string killerName)
        {
            if (CurrentState != GameState.Playing && CurrentState != GameState.ParachuteDrop) return;
            int rank = Mathf.Max(2, AliveCount);
            CurrentState = GameState.Defeat;
            if (BRMobileHUD.Instance != null)
            {
                BRMobileHUD.Instance.AddKillFeed(killerName, _player != null ? _player.playerName : "YOU", false);
                BRMobileHUD.Instance.ShowEndStats(false, rank, PlayerKills, TotalPlayerDamage, Time.time - _matchStartTime);
            }
        }

        private void Update()
        {
            if (CurrentState == GameState.Playing && !_airdropSpawned && Time.time - _matchStartTime > 38f)
            {
                _airdropSpawned = true;
                float ax = _safeZone.NextCenter.x + Random.Range(-12f, 12f);
                float az = _safeZone.NextCenter.z + Random.Range(-12f, 12f);
                Vector3 dropSpot = new Vector3(ax, BRIslandGenerator.GetTerrainHeight(ax, az) + 0.65f, az);
                BRLootPickup.Spawn(dropSpot, LootType.Weapon, WeaponType.Sniper, true);
                if (BRMobileHUD.Instance != null)
                    BRMobileHUD.Instance.ShowAnnouncement("AIRDROP INCOMING (AWM APEX)!", new Color(1f, 0.35f, 0.2f));
            }
        }

        private void SpawnOrResetPlayer(Vector3 pos)
        {
            if (_player == null)
            {
                GameObject existing = GameObject.Find("Player");
                if (existing == null) existing = new GameObject("Player");
                _player = existing.GetComponent<BRPlayerController>();
                if (_player == null) _player = existing.AddComponent<BRPlayerController>();
            }
            CharacterController cc = _player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            _player.transform.position = pos;
            if (cc != null) cc.enabled = true;
        }

        private void SpawnBots(int count)
        {
            WeaponType[] wTypes = { WeaponType.AssaultRifle, WeaponType.Shotgun, WeaponType.AssaultRifle, WeaponType.Sniper };
            Color[] suitColors =
            {
                new Color(0.55f, 0.18f, 0.16f),
                new Color(0.18f, 0.34f, 0.56f),
                new Color(0.36f, 0.22f, 0.48f),
                new Color(0.24f, 0.44f, 0.26f)
            };

            for (int i = 0; i < count; i++)
            {
                float angle = (i / (float)count) * Mathf.PI * 2f;
                float dist = Random.Range(28f, 84f);
                float bx = Mathf.Cos(angle) * dist;
                float bz = Mathf.Sin(angle) * dist;
                Vector3 pos = new Vector3(bx, BRIslandGenerator.GetTerrainHeight(bx, bz) + 0.3f, bz);

                GameObject botGo = new GameObject("Bot_" + i);
                botGo.transform.position = pos;
                BREnemyBot bot = botGo.AddComponent<BREnemyBot>();
                bot.Initialize(BotNames[i % BotNames.Length], wTypes[i % wTypes.Length], suitColors[i % suitColors.Length]);
            }
        }

        private void ClearOldEntities()
        {
            for (int i = BREnemyBot.AllBots.Count - 1; i >= 0; i--)
            {
                if (BREnemyBot.AllBots[i] != null)
                    Destroy(BREnemyBot.AllBots[i].gameObject);
            }
            for (int i = BRLootPickup.AllPickups.Count - 1; i >= 0; i--)
            {
                if (BRLootPickup.AllPickups[i] != null)
                    Destroy(BRLootPickup.AllPickups[i].gameObject);
            }
            for (int i = BRVehicle.AllVehicles.Count - 1; i >= 0; i--)
            {
                if (BRVehicle.AllVehicles[i] != null)
                    Destroy(BRVehicle.AllVehicles[i].gameObject);
            }
        }
    }
}