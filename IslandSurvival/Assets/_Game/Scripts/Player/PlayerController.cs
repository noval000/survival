using UnityEngine;
using UnityEngine.InputSystem;

namespace IslandSurvival.Player
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] private Transform view;
        [SerializeField] private float walkSpeed = 4.5f;
        [SerializeField] private float sprintSpeed = 7f;
        [SerializeField] private float jumpHeight = 1.2f;
        [SerializeField] private float gravity = -20f;
        [SerializeField] private float sensitivity = .12f;
        private CharacterController motor;
        private PlayerInventory inventory;
        private MobileControls mobileControls;
        private float vertical, pitch;
        private UnityEngine.InputSystem.Gyroscope gyro;
        private Vector3 initialSpawn;
        private Quaternion initialRotation;
        private bool respawnPrepared;
        private bool respawnUsesBag;
        private long previousBagReadyAt;
        private Vector3 preparedRespawnPosition;
        private readonly Collider[] respawnHits = new Collider[32];
        private static readonly Vector2[] respawnOffsets =
        {
            Vector2.zero,
            new Vector2(1f, 0f), new Vector2(-1f, 0f),
            new Vector2(0f, 1f), new Vector2(0f, -1f),
            new Vector2(.7071f, .7071f), new Vector2(-.7071f, .7071f),
            new Vector2(.7071f, -.7071f), new Vector2(-.7071f, -.7071f)
        };
        public bool HasBag {get;private set;}
        public Vector3 BagPosition {get;private set;}
        public long BagReadyAt {get;private set;}
        // R77: the sleeping-bag respawn anchor cools down for a fixed window
        // after each respawn; shared by the runtime and the deterministic check.
        internal const long SleepingBagCooldownSeconds = 300;
        private GameObject bagVisual;
        public bool PlaceSpawnBag(){if(HasBag||!motor.isGrounded)return false;var p=transform.position+transform.forward*1.5f;if(!Physics.Raycast(p+Vector3.up*2,Vector3.down,out var hit,4f)||hit.normal.y<.85f)return false;RestoreBag(hit.point,0);return true;}
        public void RestoreBag(Vector3 p, long ready)
        {
            if (float.IsNaN(p.sqrMagnitude) || float.IsInfinity(p.sqrMagnitude)) return;
            HasBag = true; BagPosition = p; BagReadyAt = ready;
            if (bagVisual) Destroy(bagVisual);
            bagVisual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bagVisual.name = "Спальный мешок";
            bagVisual.transform.position = p + Vector3.up * .08f;
            bagVisual.transform.localScale = new Vector3(.8f, .16f, 1.8f);
            Destroy(bagVisual.GetComponent<Collider>());
            var renderer = bagVisual.GetComponent<Renderer>();
            if (ItemVisuals.Attach(bagVisual.transform, ResourceKind.SleepingBag,
                new Bounds(Vector3.zero, Vector3.one), false)) renderer.enabled = false;
            else renderer.material.color = new Color(.27f, .34f, .19f);
        }
        public void RemoveSpawnBag(){HasBag=false;BagPosition=Vector3.zero;BagReadyAt=0;if(bagVisual)Destroy(bagVisual);bagVisual=null;}
        internal bool TryRespawn(System.Func<bool> commitDeath) => TryRespawn(commitDeath,null);

        private bool TryRandomLanding(out Vector3 position)
        {
            position = default;
            var terrain = Terrain.activeTerrain;
            if (!terrain) return false;
            var data = terrain.terrainData;
            for (int i=0; i<96; i++)
            {
                float u=UnityEngine.Random.Range(.04f,.96f), v=UnityEngine.Random.Range(.04f,.96f);
                float y=data.GetInterpolatedHeight(u,v);
                if (y<IslandLocations.SeaLevel+2.5f || data.GetSteepness(u,v)>20f) continue;
                var point=terrain.transform.position+new Vector3(u*data.size.x,y+.38f,v*data.size.z);
                if ((point-transform.position).sqrMagnitude<18f*18f || IslandLocations.Nearest(point,20f)) continue;
                if (!TryFindRespawnPosition(point,out var candidate)) continue;
                float floor=terrain.SampleHeight(candidate)+terrain.transform.position.y;
                if (Mathf.Abs(candidate.y-floor)>.8f || floor<terrain.transform.position.y+IslandLocations.SeaLevel+1f) continue;
                position=candidate;
                return true;
            }
            return false;
        }

        internal bool TryRespawn(System.Func<bool> commitDeath, bool? chooseBag)
        {
            if(respawnPrepared||commitDeath==null)return false;
            long now=System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            bool bagAvailable=chooseBag!=false&&HasBag&&now>=BagReadyAt;
            previousBagReadyAt=BagReadyAt;
            bool found=bagAvailable&&TryFindRespawnPosition(BagPosition+Vector3.up*.3f,out preparedRespawnPosition);
            respawnUsesBag=found;
            if (chooseBag==true && !found) return false;
            if (chooseBag==false) found=TryRandomLanding(out preparedRespawnPosition);
            if(!found&&!TryFindRespawnPosition(initialSpawn,out preparedRespawnPosition))return false;
            if(respawnUsesBag)BagReadyAt=now+SleepingBagCooldownSeconds;
            respawnPrepared=true;
            bool committed=false;
            try{committed=commitDeath();}
            catch{CancelRespawn();return false;}
            if(!committed){CancelRespawn();return false;}
            motor.enabled=false;
            transform.SetPositionAndRotation(preparedRespawnPosition,initialRotation);
            vertical=0;pitch=0;mobileMove=mobileLook=Vector2.zero;mobileJump=mobileSprint=false;
            motor.enabled=true;
            respawnPrepared=false;
            return true;
        }

        private bool TryFindRespawnPosition(Vector3 origin,out Vector3 position)
        {
            position=origin;
            if(!motor)motor=GetComponent<CharacterController>();
            if(!motor||!Finite(origin))return false;
            float scaleX=Mathf.Abs(transform.lossyScale.x),scaleY=Mathf.Abs(transform.lossyScale.y),scaleZ=Mathf.Abs(transform.lossyScale.z);
            float radius=motor.radius*Mathf.Max(scaleX,scaleZ);
            float height=Mathf.Max(motor.height*scaleY,radius*2f);
            if(!Finite(radius)||!Finite(height)||radius<=0||height<=0)return false;
            float searchRadius=Mathf.Max(radius*2.25f,1.9f);
            for(int i=0;i<respawnOffsets.Length;i++)
            {
                Vector2 offset=respawnOffsets[i]*searchRadius;
                Vector3 candidate=origin+new Vector3(offset.x,0,offset.y);
                Vector3 center=candidate+transform.rotation*Vector3.Scale(motor.center,transform.lossyScale);
                Vector3 axis=transform.rotation*Vector3.up;
                float segment=Mathf.Max(0,height*.5f-radius);
                Vector3 a=center-axis*segment,b=center+axis*segment;
                // Lift the query slightly so touching the supporting floor is not
                // mistaken for a wall obstruction.
                a+=axis*.02f;b+=axis*.02f;
                int count=Physics.OverlapCapsuleNonAlloc(a,b,Mathf.Max(.01f,radius-.01f),respawnHits,~0,QueryTriggerInteraction.Ignore);
                if(count==respawnHits.Length)continue;
                bool blocked=false;
                for(int hitIndex=0;hitIndex<count;hitIndex++)
                {
                    Collider hit=respawnHits[hitIndex];
                    if(!hit||hit.transform==transform||hit.transform.IsChildOf(transform))continue;
                    blocked=true;break;
                }
                if(!blocked){position=candidate;return true;}
            }
            return false;
        }

        private static bool Finite(Vector3 value)=>
            !float.IsNaN(value.x)&&!float.IsInfinity(value.x)&&
            !float.IsNaN(value.y)&&!float.IsInfinity(value.y)&&
            !float.IsNaN(value.z)&&!float.IsInfinity(value.z);
        private static bool Finite(float value)=>!float.IsNaN(value)&&!float.IsInfinity(value);
        private void CancelRespawn()
        {
            if(respawnPrepared&&respawnUsesBag)BagReadyAt=previousBagReadyAt;
            respawnPrepared=false;
            respawnUsesBag=false;
        }
        private Vector2 mobileMove, mobileLook;
        private bool mobileSprint, mobileJump;

        private void Awake()
        {
            motor = GetComponent<CharacterController>();
            if (SandboxNetwork.Dedicated)
            {
                if (motor) motor.enabled = false;
                enabled = false;
                return;
            }
            if(!GetComponent<SandboxNetwork>())gameObject.AddComponent<SandboxNetwork>();
            if(!GetComponent<IslandAudio>())gameObject.AddComponent<IslandAudio>();
            initialSpawn=transform.position;initialRotation=transform.rotation;
            if(!GetComponent<GamePause>())gameObject.AddComponent<GamePause>();
            if(!GetComponent<SurvivalVitals>())gameObject.AddComponent<SurvivalVitals>();
            if (!view && GetComponentInChildren<Camera>())
                view = GetComponentInChildren<Camera>().transform;
        }

#if UNITY_EDITOR
        internal void CheckRespawnCooldownCommit()
        {
            if(!motor)motor=GetComponent<CharacterController>();
            if(!motor)throw new System.InvalidOperationException("Нет CharacterController для проверки возрождения");
            RestoreBag(new Vector3(12,0,9),0);
            long initialReady=BagReadyAt;
            Vector3 initialPosition=transform.position;
            if(TryRespawn(()=>false)||BagReadyAt!=initialReady||transform.position!=initialPosition)
                throw new System.InvalidOperationException("Отказ записи смерти изменил точку возрождения или перезарядку спальника");
            bool persistedReady=false;
            long cooldownFloor=System.DateTimeOffset.UtcNow.ToUnixTimeSeconds()+SleepingBagCooldownSeconds-1;
            if(!TryRespawn(()=>{persistedReady=BagReadyAt>=cooldownFloor;return true;})||
                !persistedReady||BagReadyAt<cooldownFloor||
                Vector3.Distance(transform.position,new Vector3(12,.3f,9))>.001f)
                throw new System.InvalidOperationException("Успешная запись смерти не сохранила перезарядку до возрождения у спальника");
        }

        internal void CheckRespawnClearance()
        {
            if(!motor)motor=GetComponent<CharacterController>();
            if(!motor)throw new System.InvalidOperationException("Нет CharacterController для проверки безопасного возрождения");
            Vector3 oldPosition=transform.position;
            Vector3 oldInitialSpawn=initialSpawn;
            bool oldHasBag=HasBag;
            Vector3 oldBagPosition=BagPosition;
            long oldReadyAt=BagReadyAt;
            GameObject obstacle=null;
            try
            {
                motor.enabled=false;
                initialSpawn=oldPosition;
                Vector3 target=oldPosition+Vector3.right*8f;
                RestoreBag(target,0);
                obstacle=GameObject.CreatePrimitive(PrimitiveType.Cube);
                obstacle.transform.position=target+Vector3.up;
                obstacle.transform.localScale=new Vector3(3,3,3);
                Physics.SyncTransforms();
                if(!TryFindRespawnPosition(target+Vector3.up*.3f,out var offset) ||
                    Vector3.Distance(offset,target+Vector3.up*.3f)<.5f)
                    throw new System.InvalidOperationException("Поиск возрождения не обошёл занятое место у спальника");

                obstacle.transform.position=oldPosition+Vector3.up;
                obstacle.transform.localScale=new Vector3(30,30,30);
                RestoreBag(oldPosition,0);
                Physics.SyncTransforms();
                long cooldown=BagReadyAt;
                if(TryRespawn(()=>true)||BagReadyAt!=cooldown||transform.position!=oldPosition)
                    throw new System.InvalidOperationException("Возрождение состоялось без безопасной позиции");
            }
            finally
            {
                if(obstacle)Object.DestroyImmediate(obstacle);
                if(oldHasBag)RestoreBag(oldBagPosition,oldReadyAt);else RemoveSpawnBag();
                transform.position=oldPosition;initialSpawn=oldInitialSpawn;
                motor.enabled=true;
                Physics.SyncTransforms();
            }
        }
#endif

        private void Start()
        {
            mobileControls = GetComponent<MobileControls>();
            SyncGyroscopePreference();
            if (MobileControls.TouchInput && !mobileControls)
                mobileControls = gameObject.AddComponent<MobileControls>();
            if (MobileControls.MousePreview)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else if (!Application.isMobilePlatform) LockCursor();
        }

        private void SyncGyroscopePreference()
        {
            if (!Application.isMobilePlatform) return;
            gyro = UnityEngine.InputSystem.Gyroscope.current;
            if (gyro == null) return;
            bool wanted = PlayerPrefs.GetInt("game.gyro", 0) != 0;
            if (wanted && !gyro.enabled) InputSystem.EnableDevice(gyro);
            else if (!wanted && gyro.enabled) InputSystem.DisableDevice(gyro);
        }

        public void SetMove(Vector2 value) => mobileMove = Vector2.ClampMagnitude(value, 1f);
        public void AddLook(Vector2 delta) => mobileLook += delta;
        public void ResetMobileLook() => mobileLook = Vector2.zero;
        internal void ClearMobileInput()
        {
            mobileMove = mobileLook = Vector2.zero;
            mobileSprint = mobileJump = false;
        }
#if UNITY_EDITOR
        internal static void CheckMobileInputReset()
        {
            var root = new GameObject("Проверка сброса сенсорного ввода");
            root.SetActive(false);
            try
            {
                var controller = root.AddComponent<PlayerController>();
                controller.SetMove(Vector2.right);
                controller.AddLook(new Vector2(30f, -15f));
                controller.SetSprint(true);
                controller.Jump();
                controller.ClearMobileInput();
                if (controller.mobileMove != Vector2.zero || controller.mobileLook != Vector2.zero ||
                    controller.mobileSprint || controller.mobileJump)
                    throw new System.InvalidOperationException("После закрытия игрового ввода осталась активная команда");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
#endif
        public void SetSprint(bool value) => mobileSprint = value;
        public void Jump() => mobileJump = true;

        private static void LockCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void Update()
        {
            if (SandboxNetwork.Dedicated) return;
            if(SandboxNetwork.RequestedMode==2 && (!GetComponent<SandboxNetwork>() || !GetComponent<SandboxNetwork>().InitialSyncReady))return;
            if(GamePause.Paused)return;
            if (SurvivalVitals.Waiting) return;
            SyncGyroscopePreference();
            sensitivity=GamePause.NormalizeSensitivity(PlayerPrefs.GetFloat("game.sensitivity",.12f));
            if (!motor || !motor.enabled || !motor.gameObject.activeInHierarchy)
            {
                vertical = 0f;
                mobileLook = Vector2.zero;
                mobileJump = false;
                return;
            }

            if (!inventory) inventory = GetComponent<PlayerInventory>();
            bool menu = (inventory && inventory.IsOpen) ||
                (mobileControls && mobileControls.isActiveAndEnabled && mobileControls.UsesTouchHud &&
                 mobileControls.GameplayInputBlocked);
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            Vector2 move = mobileMove, look = mobileLook;
            mobileLook = Vector2.zero;
            bool sprint = mobileSprint, jump = mobileJump;
            mobileJump = false;
            if (!Application.isMobilePlatform && !menu)
            {
                if (keyboard != null)
                {
                    move += new Vector2(
                        (keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0),
                        (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0));
                    sprint |= keyboard.leftShiftKey.isPressed;
                    jump |= keyboard.spaceKey.wasPressedThisFrame;
                    if (keyboard.escapeKey.wasPressedThisFrame)
                    {
                        Cursor.lockState = CursorLockMode.None;
                        Cursor.visible = true;
                    }
                }
                if (!MobileControls.MousePreview && mouse != null)
                {
                    var builder = GetComponent<HouseBuilder>();
                    bool selecting = builder && builder.IsPickerOpen;
                    if (!selecting && mouse.leftButton.wasPressedThisFrame) LockCursor();
                    if (!selecting && Cursor.lockState == CursorLockMode.Locked) look += mouse.delta.ReadValue();
                }
            }
            if (menu) { move = look = Vector2.zero; jump = sprint = false; }
            float yawDelta = look.x * sensitivity;
            float pitchDelta = -look.y * sensitivity;
            if (!menu && Application.isMobilePlatform && PlayerPrefs.GetInt("game.gyro", 0) != 0 && gyro != null && gyro.enabled)
            {
                Vector2 gyroDelta = MobileControls.ScaleGyroDelta(gyro.angularVelocity.ReadValue(), Time.deltaTime,
                    GamePause.NormalizeGyroSensitivity(PlayerPrefs.GetFloat("game.gyroSensitivity", 1f)));
                yawDelta += gyroDelta.x;
                pitchDelta += gyroDelta.y;
            }
            if (Mathf.Abs(yawDelta) > .00001f)
                transform.Rotate(0f, yawDelta, 0f);
            pitch = Mathf.Clamp(pitch + pitchDelta, -85f, 85f);
            if (view) view.localRotation = Quaternion.Euler(pitch, 0, 0);
            move = Vector2.ClampMagnitude(move, 1f);
            var vitals=GetComponent<SurvivalVitals>();
            if(vitals){sprint=sprint&&vitals.CanSprint&&move.sqrMagnitude>.01f;jump=jump&&vitals.Stamina>=8&&!vitals.Resting;if(!vitals.Resting)vitals.TickMovement(sprint,jump&&motor.isGrounded);}
            if (motor.isGrounded && vertical < 0) vertical = -2f;
            if (motor.isGrounded && jump) vertical = Mathf.Sqrt(jumpHeight * -2f * gravity);
            vertical += gravity * Time.deltaTime;
            Vector3 velocity = (transform.right * move.x + transform.forward * move.y)
                * (sprint ? sprintSpeed : walkSpeed);
            velocity.y = vertical;
            float fallSpeed=vertical;
            var collision=motor.Move(velocity * Time.deltaTime);
            if(vitals&&(collision&CollisionFlags.Below)!=0&&fallSpeed<-12f)vitals.Damage((-fallSpeed-12f)*4f,fallSpeed<-18f);
        }
    }
}
