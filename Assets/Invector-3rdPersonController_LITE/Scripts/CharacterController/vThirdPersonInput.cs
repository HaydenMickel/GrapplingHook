using UnityEngine;

namespace Invector.vCharacterController
{
    public class vThirdPersonInput : MonoBehaviour
    {
        #region Variables       

        [Header("Controller Input")]
        public string horizontalInput = "Horizontal";
        public string verticallInput = "Vertical";
        public KeyCode jumpInput = KeyCode.Space;
        public KeyCode strafeInput = KeyCode.Tab;
        public KeyCode sprintInput = KeyCode.LeftShift;

        [Header("Camera Input")]
        public string rotateCameraXInput = "Mouse X";
        public string rotateCameraYInput = "Mouse Y";

        [Header("Cursor & Crosshair")]
        [Tooltip("Keep the cursor locked to the center while playing")]
        public bool lockCursor = true;
        [Tooltip("Key to toggle cursor lock (default: Escape)")]
        public KeyCode toggleCursorKey = KeyCode.Escape;
        [Tooltip("Optional crosshair texture (centered). If null, a simple cross is drawn.")]
        public Texture2D crosshairTexture;
        [Tooltip("Crosshair size in pixels")]
        public int crosshairSize = 16;
        [Tooltip("Crosshair color when using the fallback draw")]
        public Color crosshairColor = Color.white;

        [HideInInspector] public vThirdPersonController cc;
        [HideInInspector] public vThirdPersonCamera tpCamera;
        [HideInInspector] public Camera cameraMain;

        #endregion

        protected virtual void Start()
        {
            InitilizeController();
            InitializeTpCamera();
            ApplyCursorLock(lockCursor);
        }

        protected virtual void FixedUpdate()
        {
            if (cc != null)
            {
                cc.UpdateMotor();               // updates the ThirdPersonMotor methods
                cc.ControlLocomotionType();     // handle the controller locomotion type and movespeed
                cc.ControlRotationType();       // handle the controller rotation type
            }
        }

        protected virtual void Update()
        {
            HandleCursorToggleAndEnforce();
            InputHandle();                  // update the input methods
            if (cc != null) cc.UpdateAnimator();            // updates the Animator Parameters
        }

        public virtual void OnAnimatorMove()
        {
            if (cc != null) cc.ControlAnimatorRootMotion(); // handle root motion animations 
        }

        #region Basic Locomotion Inputs

        protected virtual void InitilizeController()
        {
            cc = GetComponent<vThirdPersonController>();

            if (cc != null)
                cc.Init();
        }

        protected virtual void InitializeTpCamera()
        {
            if (tpCamera == null)
            {
                tpCamera = FindObjectOfType<vThirdPersonCamera>();
                if (tpCamera == null)
                    return;
                if (tpCamera)
                {
                    tpCamera.SetMainTarget(this.transform);
                    tpCamera.Init();
                }
            }
        }

        protected virtual void InputHandle()
        {
            MoveInput();
            CameraInput();
            SprintInput();
            StrafeInput();
            JumpInput();
        }

        public virtual void MoveInput()
        {
            if (cc == null) return;
            cc.input.x = Input.GetAxis(horizontalInput);
            cc.input.z = Input.GetAxis(verticallInput);
        }

        protected virtual void CameraInput()
        {
            if (cc == null) return;

            if (!cameraMain)
            {
                if (!Camera.main) Debug.Log("Missing a Camera with the tag MainCamera, please add one.");
                else
                {
                    cameraMain = Camera.main;
                    cc.rotateTarget = cameraMain.transform;
                }
            }

            if (cameraMain)
            {
                cc.UpdateMoveDirection(cameraMain.transform);
            }

            if (tpCamera == null)
                return;

            var Y = Input.GetAxis(rotateCameraYInput);
            var X = Input.GetAxis(rotateCameraXInput);

            tpCamera.RotateCamera(X, Y);
        }

        protected virtual void StrafeInput()
        {
            if (Input.GetKeyDown(strafeInput) && cc != null)
                cc.Strafe();
        }

        protected virtual void SprintInput()
        {
            if (cc == null) return;

            if (Input.GetKeyDown(sprintInput))
                cc.Sprint(true);
            else if (Input.GetKeyUp(sprintInput))
                cc.Sprint(false);
        }

        /// <summary>
        /// Conditions to trigger the Jump animation & behavior
        /// </summary>
        /// <returns></returns>
        protected virtual bool JumpConditions()
        {
            if (cc == null) return false;
            return cc.isGrounded && cc.GroundAngle() < cc.slopeLimit && !cc.isJumping && !cc.stopMove;
        }

        /// <summary>
        /// Input to trigger the Jump 
        /// </summary>
        protected virtual void JumpInput()
        {
            if (Input.GetKeyDown(jumpInput) && JumpConditions())
                cc.Jump();
        }

        #endregion

        #region Cursor & Crosshair Helpers

        void ApplyCursorLock(bool locked)
        {
            if (locked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        void HandleCursorToggleAndEnforce()
        {
            // toggle with the configured key
            if (Input.GetKeyDown(toggleCursorKey))
            {
                lockCursor = !lockCursor;
                ApplyCursorLock(lockCursor);
                return;
            }

            // optional: lock on first left click if not locked yet (useful in Editor)
            if (!lockCursor && Input.GetMouseButtonDown(0))
            {
                lockCursor = true;
                ApplyCursorLock(true);
                return;
            }

            // defensive enforcement: if we want the cursor locked but something changed it, reapply
            if (lockCursor)
            {
                if (Cursor.lockState != CursorLockMode.Locked || Cursor.visible)
                    ApplyCursorLock(true);
            }
        }

        void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus && lockCursor)
                ApplyCursorLock(true);
        }

        void OnApplicationPause(bool paused)
        {
            if (!paused && lockCursor)
                ApplyCursorLock(true);
        }

        void OnGUI()
        {
            if (!lockCursor) return;

            // draw assigned texture centered
            if (crosshairTexture != null)
            {
                var size = Mathf.Max(1, crosshairSize);
                var rect = new Rect((Screen.width - size) * 0.5f, (Screen.height - size) * 0.5f, size, size);
                GUI.DrawTexture(rect, crosshairTexture);
            }
            else
            {
                // fallback: draw a thin cross
                var size = Mathf.Max(1, crosshairSize);
                var half = size * 0.5f;
                var cx = Screen.width * 0.5f;
                var cy = Screen.height * 0.5f;

                Color oldColor = GUI.color;
                GUI.color = crosshairColor;

                // vertical line
                GUI.DrawTexture(new Rect(cx - 1, cy - half, 2, size), Texture2D.whiteTexture);
                // horizontal line
                GUI.DrawTexture(new Rect(cx - half, cy - 1, size, 2), Texture2D.whiteTexture);

                GUI.color = oldColor;
            }
        }

        #endregion
    }
}