using IslandSurvival.UI;
using UnityEngine;
namespace IslandSurvival.Player
{
    public sealed class SurvivalVitals : MonoBehaviour
    {
        public float Health=100,Hunger=100,Thirst=100,Stamina=100;
        public float Bleeding {get;private set;}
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
        public bool CanSprint=>!exhausted&&Stamina>0;
        internal const float MeleeStaminaCost=8f;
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
            if(SandboxNetwork.RequestedMode==2 && (!GetComponent<SandboxNetwork>() || !GetComponent<SandboxNetwork>().InitialSyncReady))return;
            if(GamePause.Paused||!GetComponent<PlayerInventory>().SaveReady)return;
            UpdateShelterExposure();
            if(Health<=0){Respawn();return;}
            TickSurvival(Time.deltaTime);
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
#endif
        private void Respawn()
        {
            if(Time.unscaledTime<deathRetryAt)return;
            var inventory=GetComponent<PlayerInventory>();
            var drops=GetComponent<DropPersistence>();
            if((drops && !drops.Ready) || (!drops && SandboxNetwork.RequestedMode == 1))return;
            var controller=GetComponent<PlayerController>();
            var network=GetComponent<SandboxNetwork>();
            if(!inventory||!controller)return;
            if(SandboxNetwork.RequestedMode==2&&(!network||!network.TryBeginNetworkRespawn()))return;
            if(!controller.TryRespawn(inventory.DropOnDeath))
            {
                deathRetryAt=Time.unscaledTime+1f;
                return;
            }
            Restore(100,65,65,100);Bleeding=0;
            deathNoticeUntil=Time.unscaledTime+8;
            inventory.SaveForExit();
            network?.CompleteNetworkRespawn();
        }
        private void OnGUI()
        {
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
                GameplayHud.Panel(compact);
                float width = compact.width / 4f;
                Metric(new Rect(compact.x, compact.y, width, compact.height), Bleeding > 0 ? "Кровотеч." : "Здор.", Health, ArtSurface.Health, Bleeding > 0 ? "bleeding" : "heart");
                Metric(new Rect(compact.x + width, compact.y, width, compact.height), "Голод", Hunger, ArtSurface.Hunger, "food");
                Metric(new Rect(compact.x + width * 2f, compact.y, width, compact.height), "Жажда", Thirst, ArtSurface.Thirst, "water");
                Metric(new Rect(compact.x + width * 3f, compact.y, width, compact.height), "Силы", Stamina, ArtSurface.Energy, "energy");
            }
            else
            {
                Rect panel = new Rect(hud.Vitals.xMax + hud.Gap, hud.Vitals.y, hud.Vitals.width, hud.Vitals.height);
                GameplayHud.Panel(panel);
                float pad = hud.Gap * .6f;
                float row = (panel.height - pad * 2f) / 7f;
                var line = new Rect(panel.x + pad, panel.y + pad, panel.width - pad * 2f, row);
                Metric(line, "Здоровье", Health, ArtSurface.Health, Bleeding > 0 ? "bleeding" : "heart");
                line.y += row;
                Metric(line, "Голод", Hunger, ArtSurface.Hunger, "food");
                line.y += row;
                Metric(line, "Жажда", Thirst, ArtSurface.Thirst, "water");
                line.y += row;
                Metric(line, "Выносливость", Stamina, ArtSurface.Energy, "energy");
                line.y += row;
                GameplayHud.Label(line, $"{airTemperature:0} °C • Влажность {relativeHumidity:0}%", row * .70f, IslandTheme.MutedText, TextAnchor.MiddleLeft);
                line.y += row;
                string weather = atmosphere ? atmosphere.WeatherLabel : "Ясно";
                GameplayHud.Label(line, $"{weather} • Комфорт {Mathf.RoundToInt(ThermalComfort * 100)}%", row * .70f, IslandTheme.MutedText, TextAnchor.MiddleLeft);
                line.y += row;
                string exposure = shelterExposure < 1f ? "Укрытие от осадков" : "Открытая местность";
                GameplayHud.Label(line, Bleeding > 0 ? "Кровотечение • " + exposure : exposure,
                    row * .70f, Bleeding > 0 ? IslandTheme.Accent : IslandTheme.MutedText, TextAnchor.MiddleLeft, Bleeding > 0);
            }
            if (Time.unscaledTime < deathNoticeUntil)
            {
                var notice = new Rect(hud.Safe.center.x - hud.Safe.width * .21f, hud.Safe.yMin + hud.Unit * .25f,
                    hud.Safe.width * .42f, hud.Unit * .075f);
                IslandArt.Draw(notice, ArtSurface.Error);
                GameplayHud.Label(notice, "Вы погибли. Предметы остались на месте смерти.", notice.height * .45f, IslandTheme.TextColor, emphasis: true);
            }
        }

        private readonly IslandMotion.Meter[] displayVitals = new IslandMotion.Meter[4];

        private void Metric(Rect rect, string name, float value, ArtSurface fill, string icon)
        {
            float fraction = Mathf.Clamp01(value / 100f);
            var text = new Rect(rect.x, rect.y, rect.width, rect.height * .74f);
            float iconSize = Mathf.Min(text.height, text.width * .16f);
            IslandArt.DrawIcon(new Rect(text.x, text.center.y - iconSize * .5f, iconSize, iconSize), icon, IslandTheme.TextColor);
            GameplayHud.Label(new Rect(text.x + iconSize, text.y, text.width * .70f - iconSize, text.height), name,
                rect.height * .58f, IslandTheme.TextColor, TextAnchor.MiddleLeft);
            GameplayHud.Label(new Rect(text.x + text.width * .70f, text.y, text.width * .30f, text.height),
                Mathf.CeilToInt(value).ToString(), rect.height * .58f, fraction <= .25f ? IslandTheme.Accent : IslandTheme.TextColor,
                TextAnchor.MiddleRight, true);
            var track = new Rect(rect.x + 2f, rect.y + rect.height * .77f, Mathf.Max(0f, rect.width - 4f), rect.height * .15f);
            float displayed = displayVitals[(int)fill - (int)ArtSurface.Health].Sample(fraction, Time.unscaledTime);
            IslandArt.Progress(track, displayed, fill);
        }
    }
}
