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
        private float vertical, pitch;
        private UnityEngine.InputSystem.Gyroscope gyro;
        private Vector3 initialSpawn;
        private Quaternion initialRotation;
        private bool respawnPrepared;
        private bool respawnUsesBag;
        private long previousBagReadyAt;
        private Vector3 preparedRespawnPosition;
        public bool HasBag {get;private set;}
        public Vector3 BagPosition {get;private set;}
        public long BagReadyAt {get;private set;}
        private GameObject bagVisual;
        public bool PlaceSpawnBag(){if(HasBag||!motor.isGrounded)return false;var p=transform.position+transform.forward*1.5f;if(!Physics.Raycast(p+Vector3.up*2,Vector3.down,out var hit,4f)||hit.normal.y<.85f)return false;RestoreBag(hit.point,0);return true;}
        public void RestoreBag(Vector3 p,long ready){if(float.IsNaN(p.sqrMagnitude)||float.IsInfinity(p.sqrMagnitude))return;HasBag=true;BagPosition=p;BagReadyAt=ready;if(bagVisual)Destroy(bagVisual);bagVisual=GameObject.CreatePrimitive(PrimitiveType.Cube);bagVisual.name="Спальный мешок";bagVisual.transform.position=p+Vector3.up*.08f;bagVisual.transform.localScale=new Vector3(.8f,.16f,1.8f);Destroy(bagVisual.GetComponent<Collider>());bagVisual.GetComponent<Renderer>().material.color=new Color(.27f,.34f,.19f);}
        public void RemoveSpawnBag(){HasBag=false;BagPosition=Vector3.zero;BagReadyAt=0;if(bagVisual)Destroy(bagVisual);bagVisual=null;}
        internal bool TryRespawn(System.Func<bool> commitDeath)
        {
            if(respawnPrepared||commitDeath==null)return false;
            long now=System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            respawnUsesBag=HasBag&&now>=BagReadyAt;
            previousBagReadyAt=BagReadyAt;
            preparedRespawnPosition=respawnUsesBag?BagPosition+Vector3.up*.3f:initialSpawn;
            if(respawnUsesBag)BagReadyAt=now+300;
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
            if(!TryRespawn(()=>{persistedReady=BagReadyAt>=System.DateTimeOffset.UtcNow.ToUnixTimeSeconds()+299;return true;})||
                !persistedReady||BagReadyAt<System.DateTimeOffset.UtcNow.ToUnixTimeSeconds()+299||
                Vector3.Distance(transform.position,new Vector3(12,.3f,9))>.001f)
                throw new System.InvalidOperationException("Успешная запись смерти не сохранила перезарядку до возрождения у спальника");
        }
#endif

        private void Start()
        {
            SyncGyroscopePreference();
            if (!Application.isMobilePlatform) LockCursor();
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
        public void SetSprint(bool value) => mobileSprint = value;
        public void Jump() => mobileJump = true;

        private static void LockCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void Update()
        {
            if(SandboxNetwork.RequestedMode==2 && (!GetComponent<SandboxNetwork>() || !GetComponent<SandboxNetwork>().InitialSyncReady))return;
            if(GamePause.Paused)return;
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
            bool menu = inventory && inventory.IsOpen;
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
                if (mouse != null)
                {
                    var builder = GetComponent<HouseBuilder>();
                    bool selecting = builder && builder.IsPickerOpen;
                    if (!selecting && mouse.leftButton.wasPressedThisFrame) LockCursor();
                    if (!selecting && Cursor.lockState == CursorLockMode.Locked) look += mouse.delta.ReadValue();
                }
            }
            if (menu) { move = look = Vector2.zero; jump = sprint = false; }
            if (!menu && Application.isMobilePlatform && PlayerPrefs.GetInt("game.gyro", 0) != 0 && gyro != null && gyro.enabled)
            {
                Vector2 gyroDelta = MobileControls.ScaleGyroDelta(gyro.angularVelocity.ReadValue(), Time.deltaTime,
                    GamePause.NormalizeGyroSensitivity(PlayerPrefs.GetFloat("game.gyroSensitivity", 1f)));
                transform.Rotate(0f, gyroDelta.x, 0f);
                pitch = Mathf.Clamp(pitch + gyroDelta.y, -85f, 85f);
            }
            if (Mathf.Abs(look.x) > 0.0001f)
            {
                transform.Rotate(0, look.x * sensitivity, 0);
            }
            pitch = Mathf.Clamp(pitch - look.y * sensitivity, -85f, 85f);
            if (view) view.localRotation = Quaternion.Euler(pitch, 0, 0);
            move = Vector2.ClampMagnitude(move, 1f);
            var vitals=GetComponent<SurvivalVitals>();
            if(vitals){sprint=sprint&&vitals.CanSprint&&move.sqrMagnitude>.01f;jump=jump&&vitals.Stamina>=8;vitals.TickMovement(sprint,jump&&motor.isGrounded);}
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
