using UnityEngine;
using UnityEngine.InputSystem;

namespace Echoborne.Gameplay
{
    // Klavye, fare ve gamepad. Eylemleri kodda kurar, ayrı bir input asset'e bağlı değildir.
    // Oyuncudan önce güncellenir ki aynı karede okunan değerler taze olsun.
    [DefaultExecutionOrder(-100)]
    public class KeyboardMouseInput : MonoBehaviour, IPlayerInput
    {
        [SerializeField] private Camera aimCamera;

        private InputAction move, attack, skill, dash, switchWeapon, interact;
        private readonly InputAction[] potions = new InputAction[PotionBelt.Kinds];

        public bool InteractPressed { get { return interact.WasPressedThisFrame(); } }
        public Vector2 Move { get { return move.ReadValue<Vector2>(); } }
        public bool HasAim { get; private set; }
        public Vector3 AimPoint { get; private set; }
        public bool AttackPressed { get { return attack.WasPressedThisFrame(); } }
        public bool SkillPressed { get { return skill.WasPressedThisFrame(); } }
        public bool DashPressed { get { return dash.WasPressedThisFrame(); } }
        public bool SwitchPressed { get { return switchWeapon.WasPressedThisFrame(); } }

        // iksir tuşu: 1 Öfke, 2 Rüzgâr, 3 Taş Deri (gamepad: d-pad sol, yukarı, sağ); basılmadıysa -1.
        // Arayüzde (IPlayerInput) değil: bot iksir içmez.
        public int PotionPressed
        {
            get
            {
                for (int i = 0; i < potions.Length; i++)
                    if (potions[i].WasPressedThisFrame())
                        return i;
                return -1;
            }
        }

        private void Awake()
        {
            move = new InputAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            move.AddBinding("<Gamepad>/leftStick");

            attack = new InputAction("Attack", InputActionType.Button);
            attack.AddBinding("<Mouse>/leftButton");
            attack.AddBinding("<Gamepad>/buttonWest");

            skill = new InputAction("Skill", InputActionType.Button);
            skill.AddBinding("<Mouse>/rightButton");
            skill.AddBinding("<Gamepad>/buttonNorth");

            dash = new InputAction("Dash", InputActionType.Button);
            dash.AddBinding("<Keyboard>/space");
            dash.AddBinding("<Gamepad>/buttonSouth");

            switchWeapon = new InputAction("SwitchWeapon", InputActionType.Button);
            switchWeapon.AddBinding("<Keyboard>/q");
            switchWeapon.AddBinding("<Gamepad>/buttonEast");

            interact = new InputAction("Interact", InputActionType.Button);
            interact.AddBinding("<Keyboard>/e");
            interact.AddBinding("<Gamepad>/rightShoulder");

            string[] pad = { "left", "up", "right" };
            for (int i = 0; i < potions.Length; i++)
            {
                potions[i] = new InputAction("Potion" + (i + 1), InputActionType.Button);
                potions[i].AddBinding("<Keyboard>/" + (i + 1));
                potions[i].AddBinding("<Keyboard>/numpad" + (i + 1));
                potions[i].AddBinding("<Gamepad>/dpad/" + pad[i]);
            }
        }

        private void OnEnable()
        {
            move.Enable(); attack.Enable(); skill.Enable(); dash.Enable(); switchWeapon.Enable(); interact.Enable();
            foreach (InputAction p in potions) p.Enable();
        }

        private void OnDisable()
        {
            move.Disable(); attack.Disable(); skill.Disable(); dash.Disable(); switchWeapon.Disable(); interact.Disable();
            foreach (InputAction p in potions) p.Disable();
        }

        private void OnDestroy()
        {
            move.Dispose(); attack.Dispose(); skill.Dispose(); dash.Dispose(); switchWeapon.Dispose(); interact.Dispose();
            foreach (InputAction p in potions) p.Dispose();
        }

        private void Update()
        {
            Camera cam = aimCamera != null ? aimCamera : Camera.main;
            HasAim = false;
            if (cam == null || Mouse.current == null)
                return;

            Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
            Plane ground = new Plane(Vector3.up, new Vector3(0f, transform.position.y, 0f));
            float enter;
            if (ground.Raycast(ray, out enter))
            {
                AimPoint = ray.GetPoint(enter);
                HasAim = true;
            }
        }
    }
}
