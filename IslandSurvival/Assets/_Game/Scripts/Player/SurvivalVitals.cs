using IslandSurvival.UI;
using UnityEngine;
namespace IslandSurvival.Player
{
    public sealed class SurvivalVitals : MonoBehaviour
    {
        public float Health=100,Hunger=100,Thirst=100,Stamina=100;
        public float Bleeding {get;private set;}
        // R26: «отдых» — the player recovers health and stamina at a placed
        // sleeping bag. The state itself is transient and never persisted; only
        // the resulting vitals are saved, so existing v1 profiles stay valid.
        public bool Resting {get;private set;}
        public void RestoreBleeding(float value){Bleeding=float.IsNaN(value)||float.IsInfinity(value)?0:Mathf.Clamp(value,0,3);}
        public void Damage(float amount,bool wound=false)
        {
            if(GamePause.Paused||Health<=0||!GetComponent<PlayerInventory>().SaveReady||float.IsNaN(amount)||float.IsInfinity(amount)||amount<=0)return;
            var inventory=GetComponent<PlayerInventory>();
            float oldHealth=Health,oldBleeding=Bleeding;
            float health=Mathf.Max(0,Health-amount);
            float bleeding=wound&&health>0?Mathf.Min(3,Bleeding+.5f):Bleeding;
            Health=health;Bleeding=bleeding;
            if(inventory.SaveVitalsTickImmediate())return;
            Health=oldHealth;Bleeding=oldBleeding;
        }
        public bool Bandage(){if(Health<=0||(Health>=100&&Bleeding<=0))return false;Bleeding=0;Nourish(0,0,25);return true;}
        private bool exhausted;
        private float deathNoticeUntil;
        private float deathRetryAt;
        private float nextSurvivalSave;
        private IslandAtmosphere atmosphere;
        private float airTemperature=14f, relativeHumidity=65f;
        private float shelterExposure=1f;
        private float nextShelterCheck;
        private readonly RaycastHit[] shelterHits=new RaycastHit[16];
        private static float Valid(float v,float min=0)=>float.IsNaN(v)||float.IsInfinity(v)?100:Mathf.Clamp(v,min,100);
        public void Restore(float health,float hunger,float thirst,float stamina){Health=Valid(health,0);Hunger=Valid(hunger);Thirst=Valid(thirst);Stamina=Valid(stamina);exhausted=Stamina<25;}
        public void Nourish(float food,float water,float healing){Hunger=Valid(Hunger+food);Thirst=Valid(Thirst+water);if(Health>0)Health=Valid(Health+healing,0);}
        public bool CanSprint=>!exhausted&&Stamina>0&&!Resting;
        internal const float MeleeStaminaCost=8f;
        // R26 rest contract: resting requires a nearby sleeping bag and a body
        // that can actually benefit (not full, fed, hydrated and not bleeding).
        internal const float RestProximity=3f;
        internal const float RestHealthPerSecond=1.5f;
        internal const float RestStaminaPerSecond=25f;
        internal static bool CanRest(float health,float hunger,float thirst,float bleeding)=>
            health>0f&&health<100f&&hunger>0f&&thirst>0f&&bleeding<=0f;
        internal static bool NearRestPlace(Vector3 position,bool hasBag,Vector3 bagPosition)=>
            hasBag&&(position-bagPosition).sqrMagnitude<=RestProximity*RestProximity;
        // R77 death/respawn contract: respawn restores fixed vitals, clears
        // bleeding and rest, and throttles retries; the death notice duration is
        // shared by the runtime and the deterministic check.
        internal const float RespawnHealth=100f;
        internal const float RespawnHunger=65f;
        internal const float RespawnThirst=65f;
        internal const float RespawnStamina=100f;
        internal const float DeathNoticeDuration=8f;
        internal const float RespawnRetrySeconds=1f;
        internal static void RestoreAfterRespawn(SurvivalVitals vitals)
        {
            vitals.Restore(RespawnHealth,RespawnHunger,RespawnThirst,RespawnStamina);
            vitals.RestoreBleeding(0f);
            vitals.Resting=false;
        }
        public bool CanRestHere()
        {
            if(!CanRest(Health,Hunger,Thirst,Bleeding))return false;
            var controller=GetComponent<PlayerController>();
            return controller&&NearRestPlace(transform.position,controller.HasBag,controller.BagPosition);
        }
        public void EndRest(){Resting=false;}
        public bool TryToggleRest()
        {
            if(Resting){EndRest();return true;}
            if(GamePause.Paused||Health<=0)return false;
            if(!CanRestHere())return false;
            Resting=true;return true;
        }
        public bool TrySpendMeleeStamina()
        {
            if(GamePause.Paused||Health<=0||Stamina<MeleeStaminaCost)return false;
            var inventory=GetComponent<PlayerInventory>();
            if(!inventory||!inventory.SaveReady)return false;
            float oldStamina=Stamina;
            bool oldExhausted=exhausted;
            Stamina=Mathf.Max(0,Stamina-MeleeStaminaCost);
            if(Stamina<=0)exhausted=true;
            if(inventory.SaveVitalsTickImmediate())return true;
            Stamina=oldStamina;
            exhausted=oldExhausted;
            return false;
        }
        public void TickMovement(bool sprint,bool jump)
        {
            if(sprint)Stamina=Mathf.Max(0,Stamina-Time.deltaTime*12);
            else Stamina=Mathf.Min(100,Stamina+Time.deltaTime*9);
            if(jump)Stamina=Mathf.Max(0,Stamina-8);
            if(Stamina<=0)exhausted=true;
            if(Stamina>=25)exhausted=false;
        }
        private void Start(){atmosphere=GetComponent<IslandAtmosphere>();}
        public float AirTemperatureC=>airTemperature;
        public float RelativeHumidity=>relativeHumidity;
        public float ShelterExposure=>shelterExposure;
        public float ThermalComfort=>CalculateEnvironmentalThermalComfort(
            airTemperature,relativeHumidity,atmosphere?atmosphere.Overcast:0f,shelterExposure);
        private void UpdateShelterExposure()
        {
            if(Time.unscaledTime<nextShelterCheck)return;
            nextShelterCheck=Time.unscaledTime+1f;
            // A short upward probe detects an actual overhead obstruction while avoiding
            // a per-frame physics query on mobile devices.
            bool sheltered=HasOverheadShelter();
            shelterExposure=sheltered?.3f:1f;
        }
        internal bool HasOverheadShelter()
        {
            int hitCount=Physics.RaycastNonAlloc(transform.position+Vector3.up*.15f,Vector3.up,shelterHits,2.6f,~0,QueryTriggerInteraction.Ignore);
            for(int i=0;i<hitCount;i++)
            {
                Collider hit=shelterHits[i].collider;
                if(!hit)continue;
                Transform hitTransform=hit.transform;
                if(hitTransform==transform||hitTransform.IsChildOf(transform))continue;
                return true;
            }
            // A full buffer means the query may have omitted an obstruction. Prefer
            // conservative shelter over applying exposure based on an incomplete set.
            if(hitCount==shelterHits.Length)return true;
            return false;
        }
        private void Update()
        {
            if (SandboxNetwork.Dedicated) return;
            if(SandboxNetwork.RequestedMode==2 && (!GetComponent<SandboxNetwork>() || !GetComponent<SandboxNetwork>().InitialSyncReady))return;
            if(GamePause.Paused||!GetComponent<PlayerInventory>().SaveReady)return;
            UpdateShelterExposure();
            if(Health<=0){Respawn();return;}
            if(Resting)
            {
                if(!CanRestHere())EndRest();
                else TickRest(Time.deltaTime);
            }
            else TickSurvival(Time.deltaTime);
            if(Health<=0)Respawn();
        }
        private void TickSurvival(float deltaTime)
        {
            if(float.IsNaN(deltaTime)||float.IsInfinity(deltaTime)||deltaTime<=0)return;
            float oldHealth=Health,oldHunger=Hunger,oldThirst=Thirst;
            float hunger=Mathf.Max(0,Hunger-deltaTime*.035f);
            airTemperature=atmosphere?atmosphere.AirTemperatureC:14f;
            relativeHumidity=atmosphere?atmosphere.RelativeHumidity:65f;
            float humidity=CalculateShelterHumidity(relativeHumidity,atmosphere?atmosphere.Overcast:0f,shelterExposure);
            float heatStress=CalculateHeatStress(airTemperature,humidity);
            float coldStress=CalculateColdStress(airTemperature,humidity);
            float thirst=Mathf.Max(0,Thirst-deltaTime*(.055f+heatStress*.012f));
            float health=Health;
            if(hunger<=0||thirst<=0)health=Mathf.Max(0,health-deltaTime*.5f);
            health=Mathf.Max(0,health-deltaTime*(heatStress+coldStress)*.15f);
            if(Bleeding>0)health=Mathf.Max(0,health-Bleeding*deltaTime);
            Hunger=hunger;Thirst=thirst;Health=health;
            // Persist changed vitals at a bounded cadence; rollback the staged tick
            // when the profile cannot be written so a later tick can retry it.
            if(Time.unscaledTime<nextSurvivalSave)return;
            nextSurvivalSave=Time.unscaledTime+5f;
            var inventory=GetComponent<PlayerInventory>();
            if(inventory&&inventory.SaveVitalsTick())return;
            Health=oldHealth;Hunger=oldHunger;Thirst=oldThirst;
            nextSurvivalSave=Time.unscaledTime+1f;
        }
        private void TickRest(float deltaTime)
        {
            if(float.IsNaN(deltaTime)||float.IsInfinity(deltaTime)||deltaTime<=0)return;
            float oldHealth=Health,oldHunger=Hunger,oldThirst=Thirst,oldStamina=Stamina;
            airTemperature=atmosphere?atmosphere.AirTemperatureC:14f;
            relativeHumidity=atmosphere?atmosphere.RelativeHumidity:65f;
            float humidity=CalculateShelterHumidity(relativeHumidity,atmosphere?atmosphere.Overcast:0f,shelterExposure);
            float heatStress=CalculateHeatStress(airTemperature,humidity);
            // Resting still consumes food and water, but instead of survival
            // stress it recovers health and recharges stamina.
            float hunger=Mathf.Max(0,Hunger-deltaTime*.035f);
            float thirst=Mathf.Max(0,Thirst-deltaTime*(.055f+heatStress*.012f));
            float health=Health;
            if(hunger>0&&thirst>0)health=Mathf.Min(100,health+deltaTime*RestHealthPerSecond);
            else health=Mathf.Max(0,health-deltaTime*.5f);
            float stamina=Mathf.Min(100,Stamina+deltaTime*RestStaminaPerSecond);
            Hunger=hunger;Thirst=thirst;Health=health;Stamina=stamina;
            if(stamina>=25)exhausted=false;
            if(Time.unscaledTime<nextSurvivalSave)return;
            nextSurvivalSave=Time.unscaledTime+5f;
            var inventory=GetComponent<PlayerInventory>();
            if(inventory&&inventory.SaveVitalsTick())return;
            Health=oldHealth;Hunger=oldHunger;Thirst=oldThirst;Stamina=oldStamina;
            nextSurvivalSave=Time.unscaledTime+1f;
        }
        internal static float CalculateHeatStress(float celsius,float humidity=50f)
        {
            if(float.IsNaN(celsius)||float.IsInfinity(celsius)||float.IsNaN(humidity)||float.IsInfinity(humidity))return 0f;
            float humidHeat=Mathf.Clamp((humidity-50f)/100f,0f,.35f)*8f;
            return Mathf.Clamp01((celsius+humidHeat-26f)/12f);
        }
        internal static float CalculateColdStress(float celsius,float humidity=50f)
        {
            if(float.IsNaN(celsius)||float.IsInfinity(celsius)||float.IsNaN(humidity)||float.IsInfinity(humidity))return 0f;
            float dampCold=Mathf.Clamp01((humidity-50f)/50f)*3f;
            return Mathf.Clamp01((8f+dampCold-celsius)/13f);
        }
        internal static float CalculateThermalComfort(float celsius,float humidity,float shelter)
        {
            if(float.IsNaN(celsius)||float.IsInfinity(celsius)||float.IsNaN(humidity)||float.IsInfinity(humidity)||
                float.IsNaN(shelter)||float.IsInfinity(shelter))return 0f;
            float exposedHumidity=Mathf.Lerp(50f,Mathf.Clamp(humidity,0f,100f),Mathf.Clamp01(shelter));
            float heat=CalculateHeatStress(celsius,exposedHumidity);
            float cold=CalculateColdStress(celsius,exposedHumidity);
            return Mathf.Clamp01(1f-Mathf.Max(heat,cold));
        }
        internal static float CalculateEnvironmentalThermalComfort(float celsius,float humidity,float overcast,float shelter)
        {
            float shelteredHumidity=CalculateShelterHumidity(humidity,overcast,shelter);
            return CalculateThermalComfort(celsius,shelteredHumidity,1f);
        }
#if UNITY_EDITOR
        internal void CheckMeleeStaminaSave(PlayerInventory inventory)
        {
            if(!inventory)throw new System.InvalidOperationException("Нет профиля для проверки удара");
            float oldHealth=Health,oldStamina=Stamina;
            bool oldExhausted=exhausted,ready=inventory.SaveReady;
            try
            {
                inventory.EditorSaveReady=true;
                Restore(100,50,50,20);
                inventory.vitalsTickSaveOverride=()=>false;
                if(TrySpendMeleeStamina()||Stamina!=20)throw new System.InvalidOperationException("Отказ записи применил расход выносливости удара");
                inventory.vitalsTickSaveOverride=()=>true;
                if(!TrySpendMeleeStamina()||Stamina!=20-MeleeStaminaCost)throw new System.InvalidOperationException("Успешный удар не сохранил расход выносливости");
                Restore(100,50,50,7.99f);
                if(TrySpendMeleeStamina()||Stamina!=7.99f)throw new System.InvalidOperationException("Удар разрешён при недостаточной выносливости");
                Restore(100,50,50,MeleeStaminaCost);
                if(!TrySpendMeleeStamina()||Stamina!=0||CanSprint)throw new System.InvalidOperationException("Удар до нулевой выносливости обработан неверно");
            }
            finally
            {
                inventory.vitalsTickSaveOverride=null;
                Restore(oldHealth,50,50,oldStamina);exhausted=oldExhausted;inventory.EditorSaveReady=ready;
            }
        }
        internal void CheckTick(float deltaTime)
        {
            var old=atmosphere;atmosphere=null;
            try{TickSurvival(deltaTime);}finally{atmosphere=old;}
        }
        internal void CheckWound(PlayerInventory inventory)
        {
            if(!inventory)throw new System.InvalidOperationException("Нет профиля для проверки ранения");
            float oldHealth=Health,oldBleeding=Bleeding;
            bool ready=inventory.SaveReady;
            try
            {
                inventory.EditorSaveReady=true;
                Restore(70,50,40,100);RestoreBleeding(1);
                inventory.vitalsTickSaveOverride=()=>false;
                Damage(10,true);
                if(Health!=70||Bleeding!=1)throw new System.InvalidOperationException("Отказ записи применил ранение");
                inventory.vitalsTickSaveOverride=()=>true;
                Damage(10,true);
                if(Health!=60||Bleeding!=1.5f)throw new System.InvalidOperationException("Повтор ранения не сохранил здоровье и кровотечение");
            }
            finally
            {
                inventory.vitalsTickSaveOverride=null;Restore(oldHealth,50,40,100);RestoreBleeding(oldBleeding);
                inventory.EditorSaveReady=ready;
            }
        }
        internal static void CheckDeathRespawnContract()
        {
            if(RespawnHealth<=0f||RespawnHealth>100f||RespawnHunger<=0f||RespawnThirst<=0f||
                RespawnStamina<=0f||DeathNoticeDuration<=0f||RespawnRetrySeconds<=0f)
                throw new System.InvalidOperationException("Некорректные константы смерти и возрождения");
            var root=new GameObject("Проверка восстановления показателей после смерти");
            try
            {
                var vitals=root.AddComponent<SurvivalVitals>();
                vitals.Restore(1f,0f,0f,0f);vitals.RestoreBleeding(3f);vitals.Resting=true;
                RestoreAfterRespawn(vitals);
                if(vitals.Health!=RespawnHealth||vitals.Hunger!=RespawnHunger||
                    vitals.Thirst!=RespawnThirst||vitals.Stamina!=RespawnStamina||
                    vitals.Bleeding!=0f||vitals.Resting)
                    throw new System.InvalidOperationException("Возрождение не восстановило показатели или не сняло кровотечение/отдых");
            }
            finally{Object.DestroyImmediate(root);}
        }
        internal static void CheckRestContract()
        {
            if(!CanRest(70,50,50,0)||CanRest(0,50,50,0)||CanRest(100,50,50,0)||CanRest(70,0,50,0)||
                CanRest(70,50,0,0)||CanRest(70,50,50,1))
                throw new System.InvalidOperationException("Некорректные условия отдыха");
            if(!NearRestPlace(new Vector3(0,0,0),true,new Vector3(2,0,0))||
                NearRestPlace(new Vector3(0,0,0),true,new Vector3(4,0,0))||
                NearRestPlace(new Vector3(0,0,0),false,new Vector3(0,0,0))||
                NearRestPlace(new Vector3(0,0,0),true,new Vector3(float.NaN,0,0)))
                throw new System.InvalidOperationException("Некорректная близость к месту отдыха");
            if(RestHealthPerSecond<=0f||RestStaminaPerSecond<=0f||RestStaminaPerSecond<=9f)
                throw new System.InvalidOperationException("Некорректная скорость отдыха");
        }
        internal void CheckRestTick(float deltaTime)
        {
            var old=atmosphere;atmosphere=null;
            nextSurvivalSave=0f;
            try{TickRest(deltaTime);}finally{atmosphere=old;}
        }
        internal void CheckRestRecovery(PlayerController controller,PlayerInventory inventory)
        {
            if(!controller||!inventory)throw new System.InvalidOperationException("Нет компонентов для проверки отдыха");
            float oldHealth=Health,oldHunger=Hunger,oldThirst=Thirst,oldStamina=Stamina,oldBleeding=Bleeding;
            bool oldExhausted=exhausted,oldResting=Resting,ready=inventory.SaveReady;
            bool oldHasBag=controller.HasBag;Vector3 oldBag=controller.BagPosition;long oldReady=controller.BagReadyAt;
            try
            {
                inventory.EditorSaveReady=true;
                Restore(70,50,40,20);RestoreBleeding(0);EndRest();
                if(TryToggleRest()||Resting)throw new System.InvalidOperationException("Отдых разрешён без спального места");
                controller.RestoreBag(transform.position,0);
                if(!TryToggleRest()||!Resting)throw new System.InvalidOperationException("Отдых не начался у спального места");
                EndRest();
                Restore(100,50,40,20);
                if(TryToggleRest())throw new System.InvalidOperationException("Отдых разрешён при полном здоровье");
                Restore(70,0,40,20);
                if(TryToggleRest())throw new System.InvalidOperationException("Отдых разрешён при голоде");
                Restore(70,50,0,20);
                if(TryToggleRest())throw new System.InvalidOperationException("Отдых разрешён при жажде");
                Restore(70,50,40,20);RestoreBleeding(1);
                if(TryToggleRest())throw new System.InvalidOperationException("Отдых разрешён при кровотечении");
                RestoreBleeding(0);
                Restore(70,50,40,20);
                inventory.vitalsTickSaveOverride=()=>false;
                CheckRestTick(1f);
                if(Health!=70||Hunger!=50||Thirst!=40||Stamina!=20)throw new System.InvalidOperationException("Отказ записи отдыха изменил показатели");
                inventory.vitalsTickSaveOverride=()=>true;
                CheckRestTick(1f);
                if(Mathf.Abs(Health-71.5f)>.001f||Mathf.Abs(Hunger-49.965f)>.001f||
                    Mathf.Abs(Thirst-39.945f)>.001f||Stamina!=45f)
                    throw new System.InvalidOperationException("Отдых не восстановил здоровье и силы и не израсходовал пищу");
            }
            finally
            {
                inventory.vitalsTickSaveOverride=null;
                Restore(oldHealth,oldHunger,oldThirst,oldStamina);RestoreBleeding(oldBleeding);
                exhausted=oldExhausted;Resting=oldResting;inventory.EditorSaveReady=ready;
                if(oldHasBag)controller.RestoreBag(oldBag,oldReady);else controller.RemoveSpawnBag();
            }
        }
        internal static void CheckClimateExposure()
        {
            if(CalculateHeatStress(26)!=0||CalculateHeatStress(38)!=1||CalculateHeatStress(20)!=0||
                CalculateHeatStress(24,100)<=CalculateHeatStress(24,50)||
                CalculateColdStress(8)!=0||CalculateColdStress(-5)!=1||CalculateColdStress(15)!=0||
                CalculateColdStress(9,100)<=CalculateColdStress(9,50)||
                CalculateHeatStress(float.NaN)!=0||CalculateColdStress(float.PositiveInfinity)!=0)
                throw new System.InvalidOperationException("Некорректные границы температурного воздействия");
        }
        internal static void CheckThermalComfort()
        {
            float comfortable=CalculateThermalComfort(18f,50f,1f);
            float hot=CalculateThermalComfort(38f,50f,1f);
            float cold=CalculateThermalComfort(-5f,50f,1f);
            float humidCold=CalculateThermalComfort(9f,100f,1f);
            float shelteredCold=CalculateThermalComfort(9f,100f,0f);
            float rainyOpen=CalculateEnvironmentalThermalComfort(9f,96f,1f,1f);
            float rainySheltered=CalculateEnvironmentalThermalComfort(9f,96f,1f,.3f);
            float clearSheltered=CalculateEnvironmentalThermalComfort(9f,96f,0f,.3f);
            if(comfortable!=1f||hot!=0f||cold!=0f||humidCold>=shelteredCold||
                rainySheltered<=rainyOpen||clearSheltered!=CalculateEnvironmentalThermalComfort(9f,96f,0f,1f)||
                CalculateEnvironmentalThermalComfort(18f,96f,float.NaN,.3f)!=CalculateThermalComfort(18f,50f,1f)||
                CalculateThermalComfort(float.NaN,50f,1f)!=0f||CalculateThermalComfort(18f,50f,float.PositiveInfinity)!=0f)
                throw new System.InvalidOperationException("Некорректный расчёт теплового комфорта");
        }
        internal static float CalculateShelterHumidity(float humidity,float overcast,float shelter)
        {
            if(float.IsNaN(humidity)||float.IsInfinity(humidity)||float.IsNaN(overcast)||float.IsInfinity(overcast)||
                float.IsNaN(shelter)||float.IsInfinity(shelter))return 50f;
            float exposure=Mathf.Lerp(1f,Mathf.Clamp01(shelter),Mathf.Clamp01(overcast));
            return Mathf.Lerp(50f,Mathf.Clamp(humidity,0f,100f),exposure);
        }
        internal static void CheckShelterExposure()
        {
            float open=CalculateShelterHumidity(96f,1f,1f);
            float covered=CalculateShelterHumidity(96f,1f,.3f);
            float clear=CalculateShelterHumidity(96f,0f,.3f);
            if(open!=96f||covered>=open||clear!=open||
                CalculateShelterHumidity(96f,1f,0f)<50f||
                CalculateShelterHumidity(float.NaN,1f,.3f)!=50f)
                throw new System.InvalidOperationException("Некорректная защита укрытия от осадков");
        }
        internal static void CheckShelterRaycast()
        {
            var player=new GameObject("Проверка коллайдера игрока");
            GameObject roof=null;
            try
            {
                player.AddComponent<CapsuleCollider>();
                var vitals=player.AddComponent<SurvivalVitals>();
                var headCollider=new GameObject("Проверка дочернего коллайдера игрока");
                headCollider.transform.SetParent(player.transform,false);
                headCollider.transform.localPosition=Vector3.up*1.35f;
                headCollider.AddComponent<SphereCollider>().radius=.35f;
                Physics.SyncTransforms();
                if(vitals.HasOverheadShelter())throw new System.InvalidOperationException("Коллайдер игрока распознан как укрытие");
                roof=new GameObject("Проверка крыши");
                roof.transform.position=Vector3.up*2.2f;
                roof.AddComponent<BoxCollider>().size=new Vector3(3f,.2f,3f);
                Physics.SyncTransforms();
                if(!vitals.HasOverheadShelter())throw new System.InvalidOperationException("Физическое укрытие не распознано");
                Object.DestroyImmediate(roof);roof=null;
                Physics.SyncTransforms();
                if(vitals.HasOverheadShelter())throw new System.InvalidOperationException("Удалённое укрытие осталось распознано");
            }
            finally
            {
                if(roof)Object.DestroyImmediate(roof);
                if(player)Object.DestroyImmediate(player);
                Physics.SyncTransforms();
            }
        }
#else
        internal static float CalculateShelterHumidity(float humidity,float overcast,float shelter)
        {
            if(float.IsNaN(humidity)||float.IsInfinity(humidity)||float.IsNaN(overcast)||float.IsInfinity(overcast)||
                float.IsNaN(shelter)||float.IsInfinity(shelter))return 50f;
            float exposure=Mathf.Lerp(1f,Mathf.Clamp01(shelter),Mathf.Clamp01(overcast));
            return Mathf.Lerp(50f,Mathf.Clamp(humidity,0f,100f),exposure);
        }
#endif
        private static SurvivalVitals dead;
        internal static bool Waiting => dead && dead.Health<=0;
        private bool? choice;
        private bool failedRespawn;
        private CursorLockMode oldLock;
        private bool oldVisible;
        private void OnDisable() => EndChoice();
        private void EndChoice()
        {
            if (dead!=this) return;
            dead=null;
            choice=null;
            failedRespawn=false;
            Cursor.lockState=oldLock;
            Cursor.visible=oldVisible;
        }
        private void DrawChoice()
        {
            var controller=GetComponent<PlayerController>();
            if (!controller) return;
            using var theme=IslandTheme.UseGuiSkin();
            var safe=GameplayHudLayout.Current.Safe;
            float w=Mathf.Min(safe.width*.84f,safe.height*.91f);
            float h=Mathf.Min(safe.height*.8f,w*.72f);
            var card=new Rect(safe.center.x-w*.5f,safe.center.y-h*.5f,w,h);
            Rect Row(float y,float height) => new Rect(card.x+.058f*w,card.y+h*y,.884f*w,h*height);
            int depth=GUI.depth;
            bool enabledBefore=GUI.enabled;
            var tint=GUI.color;
            try
            {
                GUI.depth=-1100;
                if (Event.current.type==EventType.Repaint)
                {
                    GUI.color=new Color(.025f,.039f,.05f,.82f);
                    GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
                    GUI.color=tint;
                    IslandArt.DrawStill(card,ArtSurface.Panel);
                    GameplayHud.Label(Row(.064f,.14f),"Вы погибли",h*.099f,IslandTheme.TextColor,emphasis:true);
                    GameplayHud.Label(Row(.241f,.12f),failedRespawn ? "Не удалось возродиться. Выберите другую точку." :
                        choice.HasValue ? "Подготовка возрождения…" : "Выберите место возрождения",h*.062f,IslandTheme.MutedText);
                }
                long remaining=controller.BagReadyAt-System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                GUI.enabled=!choice.HasValue && controller.HasBag && remaining<=0;
                string bag=!controller.HasBag ? "Спальник не установлен" :
                    remaining>0 ? $"Спальник через {remaining/60}:{remaining%60:00}" : "На спальнике";
                if (GameplayHud.Button(Row(.418f,.216f),bag,"energy")) choice=true;
                GUI.enabled=!choice.HasValue;
                if (GameplayHud.Button(Row(.702f,.216f),"В случайном месте","map")) choice=false;
            }
            finally { GUI.depth=depth; GUI.enabled=enabledBefore; GUI.color=tint; }
        }
        private void Respawn()
        {
            if (dead!=this)
            {
                dead=this;
                oldLock=Cursor.lockState; oldVisible=Cursor.visible;
                choice=null; failedRespawn=false;
            }
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            if (!choice.HasValue) return;
            if(Time.unscaledTime<deathRetryAt)return;
            var inventory=GetComponent<PlayerInventory>();
            var drops=GetComponent<DropPersistence>();
            if((drops && !drops.Ready) || (!drops && SandboxNetwork.RequestedMode == 1))return;
            var controller=GetComponent<PlayerController>();
            var network=GetComponent<SandboxNetwork>();
            if(!inventory||!controller)return;
            if(SandboxNetwork.RequestedMode==2&&(!network||!network.TryBeginNetworkRespawn()))return;
            if(!controller.TryRespawn(inventory.DropOnDeath, choice))
            {
                choice=null;
                failedRespawn=true;
                deathRetryAt=Time.unscaledTime+RespawnRetrySeconds;
                return;
            }
            RestoreAfterRespawn(this);
            EndChoice();
            deathNoticeUntil=Time.unscaledTime+DeathNoticeDuration;
            inventory.SaveForExit();
            network?.CompleteNetworkRespawn();
        }
        private void OnGUI()
        {
            if (dead==this && !GamePause.Paused) { DrawChoice(); return; }
            if (GamePause.Paused || Event.current.type != EventType.Repaint) return;
            var inventory = GetComponent<PlayerInventory>();
            var network = GetComponent<SandboxNetwork>();
            if (!inventory || inventory.IsOpen || inventory.GameplayMapOpen ||
                (network && network.GameplayMapOpen)) return;
            using var theme = IslandTheme.UseGuiSkin();
            var hud = GameplayHudLayout.Current;
            var builder = GetComponent<HouseBuilder>();
            if (inventory.UsesTouchHud || (builder && builder.UsesCompactVitals))
            {
                var compact = hud.CompactVitals(PlayerPrefs.GetInt("game.mobileRightHanded", 0) != 0,
                    inventory.UsesTouchHud);
                IslandArt.DrawStill(compact, ArtSurface.HudPanel);
                Metric(HudArtwork.VitalRow(compact, hud.Gap, 0, true), Bleeding > 0 ? "Кровотеч." : "Здор.", Health, ArtSurface.HudHealth, Bleeding > 0 ? "bleeding" : "heart", compact: true);
                Metric(HudArtwork.VitalRow(compact, hud.Gap, 1, true), "Голод", Hunger, ArtSurface.HudHunger, "food", compact: true);
                Metric(HudArtwork.VitalRow(compact, hud.Gap, 2, true), "Жажда", Thirst, ArtSurface.HudThirst, "water", compact: true);
                Metric(HudArtwork.VitalRow(compact, hud.Gap, 3, true), "Силы", Stamina, ArtSurface.HudEnergy, "energy", compact: true);
            }
            else
            {
                Rect panel = hud.Vitals;
                IslandArt.DrawStill(panel, ArtSurface.HudPanel);
                Rect line = HudArtwork.VitalRow(panel, hud.Gap, 0, false);
                float row = line.height;
                Metric(line, "Здоровье", Health, ArtSurface.HudHealth, Bleeding > 0 ? "bleeding" : "heart");
                line.y += row;
                Metric(line, "Голод", Hunger, ArtSurface.HudHunger, "food");
                line.y += row;
                Metric(line, "Жажда", Thirst, ArtSurface.HudThirst, "water");
                line.y += row;
                Metric(line, "Выносливость", Stamina, ArtSurface.HudEnergy, "energy");
                line.y += row;
                string weather = atmosphere ? atmosphere.WeatherLabel : "Ясно";
                GameplayHud.Label(line, $"{airTemperature:0} °C  ·  {weather}  ·  {relativeHumidity:0}%",
                    row * .58f, IslandTheme.MutedText, TextAnchor.MiddleLeft);
                line.y += row;
                string exposure = shelterExposure < 1f ? "В укрытии" : "На воздухе";
                GameplayHud.Label(line, Bleeding > 0 ? "Кровотечение" : $"{exposure}  ·  Комфорт {ThermalComfort:P0}",
                    row * .58f, Bleeding > 0 ? IslandTheme.Health : IslandTheme.MutedText, TextAnchor.MiddleLeft, Bleeding > 0);
            }
            if (Time.unscaledTime < deathNoticeUntil)
            {
                float left = hud.Vitals.xMax + hud.Gap;
                float right = hud.Network.xMin - hud.Gap;
                var notice = new Rect(left, hud.Safe.yMin + hud.Unit * .25f, right - left, hud.Unit * .075f);
                float remaining = deathNoticeUntil - Time.unscaledTime;
                using var fade = new IslandMotion.AlphaScope(Mathf.Min(
                    IslandMotion.Ease((DeathNoticeDuration - remaining) / IslandMotion.EnterDuration),
                    IslandMotion.Ease(remaining / IslandMotion.ExitDuration)));
                SystemArtwork.Notice(notice, "Вы погибли. Предметы остались на месте смерти.",
                    NoticeTone.Error, notice.height * .45f);
            }
        }

        private readonly IslandMotion.Meter[] displayVitals = new IslandMotion.Meter[4];

        private void Metric(Rect rect, string name, float value, ArtSurface fill, string icon, bool compact = false)
        {
            float fraction = Mathf.Clamp01(value / 100f);
            float displayed = displayVitals[(int)fill - (int)ArtSurface.HudHealth].Sample(fraction, Time.unscaledTime);
            HudArtwork.Metric(rect, name, value, displayed, fill, icon, compact);
        }
    }
}
